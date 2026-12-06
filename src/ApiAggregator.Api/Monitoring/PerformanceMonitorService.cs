using Microsoft.Extensions.Options;
namespace ApiAggregator.Api.Monitoring;
/// <summary>Runs the anomaly detector on a timer and logs a warning for each slow API.</summary>
public sealed class PerformanceMonitorService : BackgroundService
{
    private readonly PerformanceAnomalyDetector _detector;
    private readonly IOptions<PerformanceMonitorOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PerformanceMonitorService> _logger;

    public PerformanceMonitorService(
        PerformanceAnomalyDetector detector,
        IOptions<PerformanceMonitorOptions> options,
        TimeProvider timeProvider,
        ILogger<PerformanceMonitorService> logger)
    {
        _detector = detector;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }
    protected override async Task ExecuteAsync(CancellationToken
    stoppingToken)
    {
        var settings = _options.Value;
        using var timer = new PeriodicTimer(settings.CheckInterval, _timeProvider);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                foreach (var anomaly in _detector.Detect())
                {
                    _logger.LogWarning(
                    "Performance anomaly: {Api} averaged {RecentMs} ms over the last {Window} ({Requests} requests) against {OverallMs} ms overall", anomaly.Api, anomaly.RecentAverageMs,
                    settings.RecentWindow, anomaly.RecentRequests, anomaly.OverallAverageMs);

                }
            }
            catch (Exception ex)
            {
                // Never let one failed check stop the service.
                _logger.LogError(ex, "Performance check failed");
            }
        }
    }
}