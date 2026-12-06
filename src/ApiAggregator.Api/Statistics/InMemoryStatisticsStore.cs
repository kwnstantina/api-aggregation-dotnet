using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
namespace ApiAggregator.Api.Statistics;
/// <summary>
/// Thread-safe in-memory statistics. One entry per API in a ConcurrentDictionary;
/// each entry has its own lock, so calls to different APIs never wait for each other,
/// and a reader always sees counts and totals that belong together.
/// </summary>
public sealed class InMemoryApiStatisticsStore: IApiStatisticsStore
{
    private readonly TimeProvider _timeProvider;
    private readonly StatisticsOptions _options;
    public InMemoryApiStatisticsStore(IOptions<StatisticsOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
    }
    private  enum Bucket
    {
        Fast = 0,
        Average = 1,
        Slow = 2
    }
    private readonly ConcurrentDictionary<string, ApiCounters> _apis = new(StringComparer.OrdinalIgnoreCase);
    public void Record(string api, TimeSpan duration, bool success)
    {
        var counters = _apis.GetOrAdd(api, _ => new ApiCounters());
        var ms = duration.TotalMilliseconds;
        var bucket = BucketFor(ms);
        var now = _timeProvider.GetUtcNow();
        lock (counters.Sync)
        {
            counters.TotalRequests++;
            counters.TotalMs += ms;
            if (!success)
            {
                counters.FailedRequests++;
            }
            counters.BucketRequests[bucket]++;
            counters.BucketTotalMs[bucket] += ms;
            // Keep recent samples for windowed averages; drop the ones past retention.

            counters.Samples.Enqueue(new Sample(now, ms));
            var cutoff = now - _options.SampleRetention;
            while (counters.Samples.TryPeek(out var oldest) && oldest.At < cutoff)
            {
                counters.Samples.Dequeue();
            }
        }
    }
    public IReadOnlyList<ApiStatistics> GetAll()
    {
        var fast = _options.FastThresholdMs;
        var slow = _options.SlowThresholdMs;
        string[] names = ["fast", "average", "slow"];
        string[] ranges = [$"< {fast} ms", $"{fast}-{slow} ms", $"> {slow}ms"];

        return _apis.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
        .Select(pair =>
        {
            var c = pair.Value;
            lock (c.Sync)
            {
                var buckets = Enumerable.Range(0, 3).Select(i => new PerformanceBucket(
                    names[i],
                    ranges[i],
                    c.BucketRequests[i],
                    AverageOf(c.BucketTotalMs[i],
                    c.BucketRequests[i]))).ToList();
               
                return new ApiStatistics(pair.Key, c.TotalRequests,c.FailedRequests, AverageOf(c.TotalMs, c.TotalRequests), buckets);
            }
        }).ToList();

    }
    public ResponseTimeSummary GetSummarySince(string api, DateTimeOffset since)
    {
        if (!_apis.TryGetValue(api, out var counters))
        {
            return new ResponseTimeSummary(0, 0);
        }
        lock (counters.Sync)
        {
            var recent = counters.Samples.Where(s => s.At >= since).ToList();
            return new ResponseTimeSummary(recent.Count,

            AverageOf(recent.Sum(s => s.Ms), recent.Count));
        }
    }


    private int BucketFor(double ms)=> (int)(ms < _options.FastThresholdMs ? Bucket.Fast
        : ms <= _options.SlowThresholdMs ? Bucket.Average
        : Bucket.Slow);
    
    private static double AverageOf(double totalMs, long count) => count == 0 ? 0 : Math.Round(totalMs / count, 1);
    private readonly record struct Sample(DateTimeOffset At, double Ms);
    private sealed class ApiCounters
    {
        public readonly Lock Sync = new();
        public long TotalRequests;
        public long FailedRequests;
        public double TotalMs;
        public readonly long[] BucketRequests = new long[3];
        public readonly double[] BucketTotalMs = new double[3];
        public readonly Queue<Sample> Samples = new();
    }
}