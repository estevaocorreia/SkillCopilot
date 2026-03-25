using System.Text.Json.Serialization;

namespace MetrumCopilotChartSkill.Models;

public sealed class JsonRpcRequest
{
    [JsonPropertyName("jsonrpc")]
    public string JsonRpc { get; set; } = "2.0";

    [JsonPropertyName("id")]
    public object Id { get; set; } = Guid.NewGuid().ToString("N");

    [JsonPropertyName("method")]
    public string Method { get; set; } = string.Empty;

    [JsonPropertyName("params")]
    public object? Params { get; set; }
}

public sealed class ToolCallParams
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("arguments")]
    public object Arguments { get; set; } = new();
}

public sealed class QuantityCandidate
{
    public int? QuantityID { get; set; }
    public string? QuantityName { get; set; }
}

public sealed class RankingRow
{
    public int SourceID { get; set; }
    public string? SourceName { get; set; }
    public int QuantityID { get; set; }
    public decimal TotalValue { get; set; }
    public int Points { get; set; }
}

public sealed class HistoryRow
{
    public int SourceID { get; set; }
    public int QuantityID { get; set; }
    public DateTime TimestampUTC { get; set; }
    public decimal Value { get; set; }
}
