using ApiAggregator.Api.Statistics;
using Microsoft.Extensions.Options;
namespace ApiAggregator.Api.Monitoring;

public sealed record PerformanceAnomaly(
    string Api,
    double RecentAverageMs,
    double OverallAverageMs,
    long RecentRequests);

public sealed class PerformanceAnomalyDetector
{
    private readonly IApiStatisticsStore _store;
    private readonly IOptions<PerformanceMonitorOptions> _options;
    private readonly TimeProvider _timeProvider;

    public PerformanceAnomalyDetector(
        IApiStatisticsStore store,
        IOptions<PerformanceMonitorOptions> options,
        TimeProvider timeProvider)
    {
        _store = store;
        _options = options;
        _timeProvider = timeProvider;
    }
    public IReadOnlyList<PerformanceAnomaly> Detect()
    {
        var settings = _options.Value;
        var since = _timeProvider.GetUtcNow() - settings.RecentWindow;
        var anomalies = new List<PerformanceAnomaly>();
        foreach (var api in _store.GetAll())
        {
            var recent = _store.GetSummarySince(api.Api, since);
            if (recent.Requests < settings.MinimumRequests ||

            api.AverageResponseTimeMs <= 0)

            {
                continue;
            }
            if (recent.AverageResponseTimeMs > api.AverageResponseTimeMs * (1

            + settings.AnomalyThreshold))

            {
                anomalies.Add(new PerformanceAnomaly(api.Api,

                recent.AverageResponseTimeMs, api.AverageResponseTimeMs, recent.Requests));

            }
        }
        return anomalies;
    }
}