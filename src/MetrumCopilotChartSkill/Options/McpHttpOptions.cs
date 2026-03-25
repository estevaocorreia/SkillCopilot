namespace MetrumCopilotChartSkill.Options;

public sealed class McpHttpOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 60;
    public string InitializeProtocolVersion { get; set; } = "2025-03-26";
    public string InitializeClientName { get; set; } = "metrum-copilot-chart-skill-http";
    public string InitializeClientVersion { get; set; } = "1.0.0";
}
