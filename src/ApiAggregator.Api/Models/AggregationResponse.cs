namespace ApiAggregator.Api.Models;

/// <summary>Where a source's items came from in this response.</summary>
public enum ProviderState
{
    /// <summary>Fetched from the external API just now.</summary>
    Live,
    /// <summary>Served from the cache; the API was not called.</summary>
    Cached,
    /// <summary>The API failed; the last good copy from the cache is returned (fallback).</summary>
    Stale,
    /// <summary>The API failed and no earlier copy exists; no items from this source.</summary>
    Failed
}

public sealed record ProviderStatus(
    string Provider,
    ProviderState State,
    int ItemCount,
    double DurationMs,
    string? Error,
    DateTimeOffset? FetchedAt); // when the data was fetched from the API; null when nothing was fetched (Failed)

public sealed record AggregationResponse(
    DateTimeOffset GeneratedAt,
    int TotalItems,
    IReadOnlyList<ProviderStatus> Providers,
    IReadOnlyList<AggregatedItem> Items);