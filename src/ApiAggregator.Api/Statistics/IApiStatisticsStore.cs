namespace ApiAggregator.Api.Statistics;
public interface IApiStatisticsStore
{
/// <summary>Records one outgoing HTTP call. Safe to call from many threads at once.</summary>
    void Record(string api, TimeSpan duration, bool success);
/// <summary>Totals since start-up for every API, split into performance buckets.</summary>
    IReadOnlyList<ApiStatistics> GetAll();
/// <summary>Request count and average for one API since the given moment.</summary>
    ResponseTimeSummary GetSummarySince(string api, DateTimeOffset since);
}