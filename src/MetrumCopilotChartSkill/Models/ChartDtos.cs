namespace MetrumCopilotChartSkill.Models;

public sealed class ChartRequest
{
    public string Metric { get; set; } = string.Empty;
    public string? SourceName { get; set; }
    public string StartUtc { get; set; } = string.Empty;
    public string EndUtc { get; set; } = string.Empty;
    public int Top { get; set; } = 5;
    public string Order { get; set; } = "desc";
    public int Take { get; set; } = 5000;
}

public sealed class ChartResponse
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string ChartType { get; set; } = string.Empty;
    public string Metric { get; set; } = string.Empty;
    public int QuantityId { get; set; }
    public string QuantityName { get; set; } = string.Empty;
    public string StartUtc { get; set; } = string.Empty;
    public string EndUtc { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string? SourceName { get; set; }
    public string? Unit { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public IReadOnlyList<ChartSeriesPoint> Points { get; set; } = Array.Empty<ChartSeriesPoint>();
}

public sealed class ChartSeriesPoint
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public string? SecondaryLabel { get; set; }
}
