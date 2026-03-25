using MetrumCopilotChartSkill.Models;

namespace MetrumCopilotChartSkill.Services;

public interface IMcpChartService
{
    Task<ChartResponse> GetRankingChartAsync(ChartRequest request, CancellationToken ct);
    Task<ChartResponse> GetHistoryChartAsync(ChartRequest request, CancellationToken ct);
    Task<ChartResponse> GetChartByEncodedPayloadAsync(string encodedPayload, CancellationToken ct);
}
