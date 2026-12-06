using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Providers;

/// <summary>
/// One external API. To add a new API: implement this interface and register it
/// with AddExternalApiProvider in Program.cs. Nothing else changes.
/// </summary>
public interface IExternalApiProvider
{
    /// <summary>Unique name, used in responses, cache keys, logs and statistics.</summary>
    string ProviderName { get; }

    /// <summary>The category of every item this provider returns: weather, news or repositories.</summary>
    string Category { get; }

    /// <summary>
    /// Fetches items and maps them to the shared model.
    /// Returns an empty list when the API answered but found nothing (e.g. unknown location).
    /// Throws when the API failed (error status, empty body, timeout); the aggregator then
    /// falls back to the last good data. Never catches errors itself.
    /// </summary>
    Task<IReadOnlyList<AggregatedItem>> FetchAsync(AggregationQuery query, CancellationToken cancellationToken);
}
