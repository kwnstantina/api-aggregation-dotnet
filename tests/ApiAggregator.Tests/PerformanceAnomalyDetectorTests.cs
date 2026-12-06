using ApiAggregator.Api.Monitoring;
using ApiAggregator.Api.Statistics;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
namespace ApiAggregator.Tests;

public sealed class PerformanceAnomalyDetectorTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly InMemoryApiStatisticsStore _store;
    private readonly PerformanceAnomalyDetector _detector;
    public PerformanceAnomalyDetectorTests()
    {
        _store = new InMemoryApiStatisticsStore(Options.Create(new

        StatisticsOptions()), _time);

        var options = new PerformanceMonitorOptions
        {
            RecentWindow = TimeSpan.FromMinutes(5),
            AnomalyThreshold = 0.5,
            MinimumRequests = 3
        };

        _detector = new PerformanceAnomalyDetector(_store, Options.Create(options), _time);
    }
    private void Record(string api, int count, double ms)
    {
        for (var i = 0; i < count; i++)
        {
            _store.Record(api, TimeSpan.FromMilliseconds(ms), success: true);
        }
    }
    [Fact]
    public void Flags_an_api_that_got_much_slower_recently()
    {
        Record("news", 10, ms: 100); // baseline, 10 minutes ago
        _time.Advance(TimeSpan.FromMinutes(10));
        Record("news", 5, ms: 400); // last 5 minutes
                                    // Overall = (10 x 100 + 5 x 400) / 15 = 200 ms. Recent = 400 ms, more than 1.5 x 200.

        var anomaly = Assert.Single(_detector.Detect());
        Assert.Equal("news", anomaly.Api);
        Assert.Equal(400, anomaly.RecentAverageMs);
        Assert.Equal(200, anomaly.OverallAverageMs);
    }
    [Fact]
    public void Ignores_an_api_with_steady_performance()
    {
        Record("news", 10, ms: 100);
        _time.Advance(TimeSpan.FromMinutes(10));
        Record("news", 5, ms: 120);
        Assert.Empty(_detector.Detect());
    }
    [Fact]
    public void Ignores_too_few_recent_requests()
    {
        Record("news", 10, ms: 100);
        _time.Advance(TimeSpan.FromMinutes(10));
        Record("news", 2, ms: 1_000); // only 2, minimum is 3
        Assert.Empty(_detector.Detect());
    }
}