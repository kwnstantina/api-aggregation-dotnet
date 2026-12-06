using System.Globalization;
using ApiAggregator.Api.Models;
using ApiAggregator.Api.Providers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace ApiAggregator.Api.Services;

public sealed class AggregationService : IAggregationService
{
    private readonly IEnumerable<IExternalApiProvider> _providers;
    private readonly IMemoryCache _cache;
    private readonly IOptions<AggregationOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AggregationService> _logger;

    public AggregationService(
        IEnumerable<IExternalApiProvider> providers,
        IMemoryCache cache,
        IOptions<AggregationOptions> options,
        TimeProvider timeProvider,
        ILogger<AggregationService> logger)
    {
        _providers = providers;
        _cache = cache;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<AggregationResponse> AggregateAsync(
        AggregationQuery query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var selected = _providers
            .Where(provider => string.IsNullOrWhiteSpace(query.Category)
                || provider.Category.Equals(query.Category, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var results = await Task.WhenAll(selected.Select(
            provider => FetchFromProviderAsync(provider, query, cancellationToken)));
        cancellationToken.ThrowIfCancellationRequested();

        var matching = results.SelectMany(result => result.Items)
            .Where(item => query.From is null || item.Date >= query.From)
            .Where(item => query.To is null || item.Date <= query.To);

        var sorted = Sort(matching, query.SortBy, query.Order).ToList();

        return new AggregationResponse(
            GeneratedAt: _timeProvider.GetUtcNow(),
            TotalItems: sorted.Count,
            Providers: results.Select(result => result.Status).ToList(),
            Items: sorted.Take(query.Limit).ToList());
    }

    private async Task<ProviderResult> FetchFromProviderAsync(
        IExternalApiProvider provider, AggregationQuery query, CancellationToken cancellationToken)
    {
        var started = _timeProvider.GetTimestamp();
        var freshKey = CreateCacheKey("fresh", provider, query);
        var staleKey = CreateCacheKey("stale", provider, query);

        if (_cache.TryGetValue(freshKey, out CachedResult? cached) && cached is not null)
        return Result(cached.Items, cached.FetchedAt, ProviderState.Cached, null);

        IReadOnlyList<AggregatedItem> items;
        try
        {
            items = await provider.FetchAsync(query, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Provider {Provider} failed; checking fallback", provider.ProviderName);

            if (_cache.TryGetValue(staleKey, out CachedResult? stale) && stale is not null)
                return Result(stale.Items, stale.FetchedAt, ProviderState.Stale, "Provider unavailable; showing the last good data.");

            return Result(Array.Empty<AggregatedItem>(), _timeProvider.GetUtcNow(),
                ProviderState.Failed, "Provider unavailable.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var fetched = new CachedResult(items, _timeProvider.GetUtcNow());
        var settings = _options.Value;

        _cache.Set(freshKey, fetched, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = settings.CacheDuration,
            Size = 1
        });
        _cache.Set(staleKey, fetched, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = settings.StaleDataDuration,
            Size = 1
        });

        return Result(fetched.Items, fetched.FetchedAt, ProviderState.Live, null);

        ProviderResult Result(IReadOnlyList<AggregatedItem> items, DateTimeOffset fetchedAt, ProviderState state, string? error) =>
            new(items, new ProviderStatus(
                provider.ProviderName,
                state,
                items.Count,
                _timeProvider.GetElapsedTime(started).TotalMilliseconds,
                error,
                fetchedAt));
    }

      private static CacheKey CreateCacheKey(string kind, IExternalApiProvider provider, AggregationQuery query) =>
        new(kind, provider.ProviderName,
            Normalize(query.Search), Normalize(query.Location),
            query.From?.ToString("O", CultureInfo.InvariantCulture),
            query.To?.ToString("O", CultureInfo.InvariantCulture),
            query.SortBy, query.Order);

    private static string Normalize(string value) => value.Trim().ToLowerInvariant();

    private static IEnumerable<AggregatedItem> Sort(
        IEnumerable<AggregatedItem> items, SortBy sortBy, SortOrder order) =>
        (sortBy, order) switch
        {
            (SortBy.Relevance, SortOrder.Asc) => items.OrderBy(item => item.Relevance)
                .ThenByDescending(item => item.Date),
            (SortBy.Relevance, _) => items.OrderByDescending(item => item.Relevance)
                .ThenByDescending(item => item.Date),
            (_, SortOrder.Asc) => items.OrderBy(item => item.Date),
            _ => items.OrderByDescending(item => item.Date)
        };

  private sealed record CacheKey(
        string Kind, 
        string Provider, 
        string Search, 
        string Location,
        string? From, 
        string? To, 
        SortBy SortBy, 
        SortOrder Order);

    private sealed record CachedResult(IReadOnlyList<AggregatedItem> Items, DateTimeOffset FetchedAt);

    private sealed record ProviderResult(IReadOnlyList<AggregatedItem> Items, ProviderStatus Status);
}
