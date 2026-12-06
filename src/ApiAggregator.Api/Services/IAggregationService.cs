using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Services;

public interface IAggregationService
{
    Task<AggregationResponse> AggregateAsync(AggregationQuery query, CancellationToken cancellationToken);
}
