using ApiAggregator.Api.Statistics;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace ApiAggregator.Tests;

public sealed class InMemoryApiStatisticsStoreTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));

    private InMemoryApiStatisticsStore CreateStore() =>
        new(Options.Create(new StatisticsOptions { FastThresholdMs = 100, SlowThresholdMs = 200 }), _time);

    [Theory]
    [InlineData(50, "fast")]
    [InlineData(99.9, "fast")]
    [InlineData(100, "average")]
    [InlineData(200, "average")]
    [InlineData(200.1, "slow")]
    public void Puts_each_call_in_the_right_bucket(double ms, string expectedBucket)
    {
        var store = CreateStore();
        store.Record("news", TimeSpan.FromMilliseconds(ms), success: true);

        var stats = Assert.Single(store.GetAll());
        Assert.Equal(1, Assert.Single(stats.Buckets, b => b.Name == expectedBucket).Requests);
    }

    [Fact]
    public void Calculates_totals_and_averages_per_api()
    {
        var store = CreateStore();
        store.Record("news", TimeSpan.FromMilliseconds(50), success: true);
        store.Record("news", TimeSpan.FromMilliseconds(70), success: true);
        store.Record("news", TimeSpan.FromMilliseconds(300), success: false);
        store.Record("github", TimeSpan.FromMilliseconds(150), success: true);

        var news = Assert.Single(store.GetAll(), s => s.Api == "news");
        Assert.Equal(3, news.TotalRequests);
        Assert.Equal(1, news.FailedRequests);
        Assert.Equal(140, news.AverageResponseTimeMs);
        Assert.Equal(60, news.Buckets.Single(b => b.Name == "fast").AverageResponseTimeMs);
    }

    [Fact]
    public async Task Counts_correctly_when_many_threads_record_at_once()
    {
        var store = CreateStore();
        string[] apis = ["news", "github", "weather"];
        await Parallel.ForAsync(0, 30_000, (i, _) =>
        {
            store.Record(apis[i % 3], TimeSpan.FromMilliseconds(i % 300), success: true);
            return ValueTask.CompletedTask;
        });

        var all = store.GetAll();
        Assert.Equal(3, all.Count);
        Assert.All(all, stats =>
        {
            Assert.Equal(10_000, stats.TotalRequests);
            Assert.Equal(stats.TotalRequests, stats.Buckets.Sum(b => b.Requests));
        });
    }

    [Fact]
    public void Summary_since_only_counts_recent_calls()
    {
        var store = CreateStore();
        store.Record("news", TimeSpan.FromMilliseconds(100), success: true);
        _time.Advance(TimeSpan.FromMinutes(10));
        store.Record("news", TimeSpan.FromMilliseconds(300), success: true);

        var recent = store.GetSummarySince("news", _time.GetUtcNow().AddMinutes(-5));
        Assert.Equal(1, recent.Requests);
        Assert.Equal(300, recent.AverageResponseTimeMs);
    }

    [Fact]
    public void Unknown_api_has_an_empty_summary()
    {
        var summary = CreateStore().GetSummarySince("nope", DateTimeOffset.MinValue);
        Assert.Equal(0, summary.Requests);
        Assert.Equal(0, summary.AverageResponseTimeMs);
    }
}
