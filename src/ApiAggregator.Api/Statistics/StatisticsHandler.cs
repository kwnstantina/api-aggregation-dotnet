namespace ApiAggregator.Api.Statistics;
/// <summary>
/// Sits in each source's HttpClient pipeline and times every outgoing call,
/// including each retry attempt, then records it in the statistics store.
/// </summary>
public sealed class StatisticsHandler : DelegatingHandler
{
    private readonly IApiStatisticsStore store;
    private readonly string apiName;
    private readonly TimeProvider timeProvider;
    public StatisticsHandler(IApiStatisticsStore store, string apiName, TimeProvider timeProvider)
    {
        this.store = store;
        this.apiName = apiName;
        this.timeProvider = timeProvider;
    }
  
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var started = timeProvider.GetTimestamp();
        var success = false;
        try
        {
            var response = await base.SendAsync(request, cancellationToken);
            success = response.IsSuccessStatusCode;
            return response;
        }
        finally
        {
            // Runs for failures and timeouts too, so slow failing calls are counted.
            store.Record(apiName, timeProvider.GetElapsedTime(started), success);
        }
    }
}