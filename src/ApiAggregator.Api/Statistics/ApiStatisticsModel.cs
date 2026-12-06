namespace ApiAggregator.Api.Statistics;
/// <summary>Statistics for one external API, returned by GET
//api/statistics.</summary>
public sealed record ApiStatistics(
    string Api,
    long TotalRequests,
    long FailedRequests,
    double AverageResponseTimeMs,
    IReadOnlyList<PerformanceBucket> Buckets);
    
/// <summary>Requests that fell in one speed band, e.g. "fast" (under 100ms).</summary>
public sealed record PerformanceBucket(
    string Name,
    string Range,
    long Requests,
    double AverageResponseTimeMs);

/// <summary>Request count and average for a time window.</summary>
public sealed record ResponseTimeSummary(
    long Requests,
    double AverageResponseTimeMs);