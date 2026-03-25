using MetrumCopilotChartSkill.Models;
using MetrumCopilotChartSkill.Options;
using MetrumCopilotChartSkill.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<McpHttpOptions>(builder.Configuration.GetSection("McpHttp"));
builder.Services.Configure<SkillManifestOptions>(builder.Configuration.GetSection("SkillManifest"));
builder.Services.AddHttpClient<McpHttpClient>();
builder.Services.AddSingleton<IMcpChartService, McpChartService>();
builder.Services.AddSingleton<SvgChartRenderer>();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();
app.UseStaticFiles();

app.MapGet("/", () => Results.Ok(new
{
    name = "Metrum Copilot Chart Skill",
    status = "ok",
    endpoints = new[]
    {
        "/api/charts/ranking",
        "/api/charts/history",
        "/api/charts/render",
        "/manifest/plugin.json",
        "/manifest/openapi.json"
    }
}));

app.MapGet("/api/charts/ranking", async (
    string metric,
    string startUtc,
    string endUtc,
    int? top,
    string? order,
    IMcpChartService charts,
    CancellationToken ct) =>
{
    var request = new ChartRequest
    {
        Metric = metric,
        StartUtc = startUtc,
        EndUtc = endUtc,
        Top = top ?? 5,
        Order = string.IsNullOrWhiteSpace(order) ? "desc" : order
    };

    var response = await charts.GetRankingChartAsync(request, ct);
    return Results.Ok(response);
});

app.MapGet("/api/charts/history", async (
    string sourceName,
    string metric,
    string startUtc,
    string endUtc,
    int? take,
    IMcpChartService charts,
    CancellationToken ct) =>
{
    var request = new ChartRequest
    {
        SourceName = sourceName,
        Metric = metric,
        StartUtc = startUtc,
        EndUtc = endUtc,
        Take = take ?? 5000
    };

    var response = await charts.GetHistoryChartAsync(request, ct);
    return Results.Ok(response);
});

app.MapGet("/api/charts/render", async (
    string payload,
    IMcpChartService charts,
    SvgChartRenderer renderer,
    CancellationToken ct) =>
{
    var chart = await charts.GetChartByEncodedPayloadAsync(payload, ct);
    var svg = renderer.Render(chart);
    return Results.Text(svg, "image/svg+xml");
});

app.MapGet("/manifest/plugin.json", (IWebHostEnvironment env) =>
{
    var path = Path.Combine(env.WebRootPath, "manifest", "plugin.json");
    return Results.File(path, "application/json");
});

app.MapGet("/manifest/openapi.json", (IWebHostEnvironment env) =>
{
    var path = Path.Combine(env.WebRootPath, "manifest", "openapi.json");
    return Results.File(path, "application/json");
});

app.Run();
