using System.Globalization;
using System.Text;
using System.Text.Json;
using MetrumCopilotChartSkill.Models;
using MetrumCopilotChartSkill.Options;
using Microsoft.Extensions.Options;

namespace MetrumCopilotChartSkill.Services;

public sealed class McpChartService : IMcpChartService
{
    private readonly McpHttpClient _mcp;
    private readonly SkillManifestOptions _manifest;

    public McpChartService(McpHttpClient mcp, IOptions<SkillManifestOptions> manifest)
    {
        _mcp = mcp;
        _manifest = manifest.Value;
    }

    public async Task<ChartResponse> GetRankingChartAsync(ChartRequest request, CancellationToken ct)
    {
        var quantity = await ResolveQuantityAsync(request.Metric, ct);

        var payload = new
        {
            QuantityID = quantity.QuantityId,
            InicioUtc = request.StartUtc,
            FimUtc = request.EndUtc,
            Mode = "ranking",
            Top = request.Top
        };

        using var doc = await _mcp.CallToolAsync("quantity_values", payload, ct);
        var rows = ReadRankingRows(doc.RootElement);

        var ordered = request.Order.Equals("asc", StringComparison.OrdinalIgnoreCase)
            ? rows.OrderBy(x => x.TotalValue).ToList()
            : rows.OrderByDescending(x => x.TotalValue).ToList();

        var points = ordered
            .Select(x => new ChartSeriesPoint
            {
                Label = x.SourceName ?? $"Source {x.SourceID}",
                Value = Math.Round(x.TotalValue, 2),
                SecondaryLabel = $"SourceID {x.SourceID}"
            })
            .ToList();

        var leader = points.FirstOrDefault();
        var response = new ChartResponse
        {
            Title = $"Ranking de {quantity.QuantityName}",
            Subtitle = $"{request.StartUtc} até {request.EndUtc}",
            ChartType = "horizontalBar",
            Metric = request.Metric,
            QuantityId = quantity.QuantityId,
            QuantityName = quantity.QuantityName,
            StartUtc = request.StartUtc,
            EndUtc = request.EndUtc,
            Summary = leader is null
                ? "Nenhum dado encontrado para o período."
                : $"Maior valor: {leader.Label} com {leader.Value.ToString("N2", CultureInfo.GetCultureInfo("pt-BR"))}.",
            Points = points
        };

        response.ImageUrl = BuildRenderUrl(response);
        return response;
    }

    public async Task<ChartResponse> GetHistoryChartAsync(ChartRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.SourceName))
            throw new ArgumentException("SourceName é obrigatório para gráfico histórico.");

        var quantity = await ResolveQuantityAsync(request.Metric, ct);

        var payload = new
        {
            SourceName = request.SourceName,
            QuantityID = quantity.QuantityId,
            InicioUtc = request.StartUtc,
            FimUtc = request.EndUtc,
            Mode = "history",
            Take = request.Take
        };

        using var doc = await _mcp.CallToolAsync("quantity_values", payload, ct);
        var rows = ReadHistoryRows(doc.RootElement);

        var points = rows
            .OrderBy(x => x.TimestampUTC)
            .Select(x => new ChartSeriesPoint
            {
                Label = x.TimestampUTC.ToString("yyyy-MM-dd HH:mm"),
                Value = Math.Round(x.Value, 2),
                SecondaryLabel = request.SourceName
            })
            .ToList();

        var response = new ChartResponse
        {
            Title = $"Histórico de {quantity.QuantityName}",
            Subtitle = $"{request.SourceName} • {request.StartUtc} até {request.EndUtc}",
            ChartType = "line",
            Metric = request.Metric,
            QuantityId = quantity.QuantityId,
            QuantityName = quantity.QuantityName,
            SourceName = request.SourceName,
            StartUtc = request.StartUtc,
            EndUtc = request.EndUtc,
            Summary = points.Count == 0
                ? "Nenhum dado encontrado para o período."
                : $"Foram encontrados {points.Count} pontos para {request.SourceName}.",
            Points = points
        };

        response.ImageUrl = BuildRenderUrl(response);
        return response;
    }

    public Task<ChartResponse> GetChartByEncodedPayloadAsync(string encodedPayload, CancellationToken ct)
    {
        var json = Encoding.UTF8.GetString(Convert.FromBase64String(encodedPayload));
        var response = JsonSerializer.Deserialize<ChartResponse>(json)
            ?? throw new InvalidOperationException("Payload de gráfico inválido.");
        return Task.FromResult(response);
    }

    private string BuildRenderUrl(ChartResponse response)
    {
        var json = JsonSerializer.Serialize(response);
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        return $"{_manifest.BaseUrl.TrimEnd('/')}/api/charts/render?payload={Uri.EscapeDataString(encoded)}";
    }

    private async Task<(int QuantityId, string QuantityName)> ResolveQuantityAsync(string metric, CancellationToken ct)
    {
        var payload = new { Search = metric, Take = 20, Skip = 0 };
        using var doc = await _mcp.CallToolAsync("quantity_list", payload, ct);
        var candidates = ReadQuantityCandidates(doc.RootElement).ToList();

        if (candidates.Count == 0)
            throw new InvalidOperationException($"Nenhuma quantity encontrada para '{metric}'.");

        var normalizedMetric = metric.Trim().ToLowerInvariant();
        var ranked = candidates
            .Select(x => new
            {
                Candidate = x,
                Score = ScoreCandidate(normalizedMetric, x.QuantityName ?? string.Empty)
            })
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Candidate.QuantityName)
            .First();

        if (!ranked.Candidate.QuantityID.HasValue)
            throw new InvalidOperationException("A quantity encontrada não possui QuantityID.");

        return (ranked.Candidate.QuantityID.Value, ranked.Candidate.QuantityName ?? $"Quantity {ranked.Candidate.QuantityID.Value}");
    }

    private static int ScoreCandidate(string metric, string quantityName)
    {
        var name = quantityName.Trim().ToLowerInvariant();
        if (name == metric) return 100;

        if (metric.Contains("consumo") || metric.Contains("energia") || metric.Contains("kwh"))
        {
            if (name.Contains("active energy delivered")) return 95;
            if (name.Contains("energy delivered")) return 90;
            if (name.Contains("kwh")) return 85;
            if (name.Contains("energy")) return 75;
        }

        if (metric.Contains("demanda") || metric.Contains("potência") || metric.Contains("kw"))
        {
            if (name.Contains("active power")) return 95;
            if (name.Contains("demand")) return 90;
            if (name.Contains("kw")) return 85;
        }

        if (metric.Contains("tensão"))
        {
            if (name.Contains("voltage")) return 95;
            if (name.Contains("vln")) return 90;
            if (name.Contains("vll")) return 85;
        }

        if (metric.Contains("corrente"))
        {
            if (name.Contains("current")) return 95;
            if (name == "a") return 80;
        }

        if (metric.Contains("fator de potência"))
        {
            if (name.Contains("power factor")) return 95;
            if (name == "pf") return 85;
        }

        if (name.Contains(metric)) return 60;
        return 10;
    }

    private static IEnumerable<QuantityCandidate> ReadQuantityCandidates(JsonElement root)
    {
        if (!TryGetStructuredContent(root, out var content)) yield break;

        if (content.TryGetProperty("Rows", out var rows) || content.TryGetProperty("rows", out rows))
        {
            foreach (var item in rows.EnumerateArray())
                yield return JsonSerializer.Deserialize<QuantityCandidate>(item.GetRawText()) ?? new QuantityCandidate();
        }
    }

    private static List<RankingRow> ReadRankingRows(JsonElement root)
    {
        if (!TryGetStructuredContent(root, out var content)) return new();

        if (content.TryGetProperty("RankingRows", out var rows) || content.TryGetProperty("rankingRows", out rows))
        {
            return rows.EnumerateArray()
                .Select(x => JsonSerializer.Deserialize<RankingRow>(x.GetRawText())!)
                .Where(x => x is not null)
                .ToList()!;
        }

        return new();
    }

    private static List<HistoryRow> ReadHistoryRows(JsonElement root)
    {
        if (!TryGetStructuredContent(root, out var content)) return new();

        if (content.TryGetProperty("Rows", out var rows) || content.TryGetProperty("rows", out rows))
        {
            return rows.EnumerateArray()
                .Select(x => JsonSerializer.Deserialize<HistoryRow>(x.GetRawText())!)
                .Where(x => x is not null)
                .ToList()!;
        }

        return new();
    }

    private static bool TryGetStructuredContent(JsonElement root, out JsonElement structuredContent)
    {
        structuredContent = default;

        if (root.TryGetProperty("result", out var result) &&
            result.TryGetProperty("content", out var contentArray) &&
            contentArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in contentArray.EnumerateArray())
            {
                if (item.TryGetProperty("structuredContent", out structuredContent))
                    return true;
            }
        }

        return false;
    }
}
