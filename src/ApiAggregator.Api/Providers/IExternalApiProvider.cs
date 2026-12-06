using ApiAggregator.Api.Models;

public interface IExternalApiProvider
{
  string ProviderName { get; }
  string Category { get; }
  Task<IReadOnlyList<AggregatedItem>> FetchAsync(AggregationQuery query,  CancellationToken cancellationToken);
}