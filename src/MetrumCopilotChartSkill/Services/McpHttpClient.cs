using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MetrumCopilotChartSkill.Models;
using MetrumCopilotChartSkill.Options;

namespace MetrumCopilotChartSkill.Services;

public sealed class McpHttpClient
{
    private readonly HttpClient _httpClient;
    private readonly McpHttpOptions _options;
    private readonly ILogger<McpHttpClient> _logger;
    private string? _sessionId;
    private bool _initialized;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public McpHttpClient(HttpClient httpClient, IOptions<McpHttpOptions> options, ILogger<McpHttpClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
        _httpClient.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
    }

    public async Task<JsonDocument> CallToolAsync(string toolName, object arguments, CancellationToken ct)
    {
        await EnsureInitializedAsync(ct);

        var request = new JsonRpcRequest
        {
            Method = "tools/call",
            Params = new ToolCallParams
            {
                Name = toolName,
                Arguments = arguments
            }
        };

        return await PostJsonAsync(request, ct);
    }

    private async Task EnsureInitializedAsync(CancellationToken ct)
    {
        if (_initialized) return;

        await _lock.WaitAsync(ct);
        try
        {
            if (_initialized) return;

            var request = new JsonRpcRequest
            {
                Method = "initialize",
                Params = new
                {
                    protocolVersion = _options.InitializeProtocolVersion,
                    capabilities = new { },
                    clientInfo = new
                    {
                        name = _options.InitializeClientName,
                        version = _options.InitializeClientVersion
                    }
                }
            };

            using var response = await SendAsync(request, ct);
            if (response.Headers.TryGetValues("Mcp-Session-Id", out var values))
                _sessionId = values.FirstOrDefault();

            var json = await response.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException("Inicialização MCP retornou resposta vazia.");

            using var _ = JsonDocument.Parse(json);
            _initialized = true;
            _logger.LogInformation("Sessão MCP inicializada. SessionId={SessionId}", _sessionId ?? "stateless");
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<JsonDocument> PostJsonAsync(JsonRpcRequest request, CancellationToken ct)
    {
        using var response = await SendAsync(request, ct);
        var json = await response.Content.ReadAsStringAsync(ct);
        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidOperationException("Resposta MCP vazia.");

        return JsonDocument.Parse(json);
    }

    private async Task<HttpResponseMessage> SendAsync(JsonRpcRequest request, CancellationToken ct)
    {
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, _options.BaseUrl);
        httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        if (!string.IsNullOrWhiteSpace(_sessionId))
            httpRequest.Headers.TryAddWithoutValidation("Mcp-Session-Id", _sessionId);

        var payload = JsonSerializer.Serialize(request);
        httpRequest.Content = new StringContent(payload, Encoding.UTF8, "application/json");

        var response = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        return response;
    }
}
