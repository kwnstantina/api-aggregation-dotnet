namespace ApiAggregator.Api.Services;

public sealed class AggregationOptions
{
    public const string SectionName = "Aggregation";

    /// <summary>How long a good result is served from cache before the API is called again.</summary>
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>How long the last good result is kept as a fallback for when the API is down.</summary>
    public TimeSpan StaleDataDuration { get; set; } = TimeSpan.FromHours(1);
}
