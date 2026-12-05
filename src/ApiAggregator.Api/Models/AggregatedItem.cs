
namespace ApiAggregator.Api.Models;
/// <summary>
/// One Item in the aggregated feed.
/// </summary>
public sealed record AggregatedItem
{
    /// <summary>
    /// The stable identifier of the aggregated item ex: weather:athens, news:12345
    /// </summary>
    public required string Id { get; init; }
    /// <summary>
    /// The Provider of the aggregated item.
    /// </summary>
    public required string Provider { get; init; }
    /// <summary>
    /// The category of the aggregated item.
    /// </summary>
    public required string Category { get; init; }
    /// <summary>
    /// The title of the aggregated item.
    /// </summary>
    public required string Title { get; init; }
    /// <summary>
    /// The description of the aggregated item.
    /// </summary>
    public string? Description { get; init; }
    /// <summary>
    /// The URL of the aggregated item.
    /// </summary>
    public Uri? Url { get; init; }
    /// <summary>
    /// The date and time of the aggregated item.
    /// </summary>
    public required DateTimeOffset Date { get; init; }

    /// <summary>
    /// The relevance of the aggregated item (0-1).
    /// </summary>
    public double Relevance { get; init; }

    /// <summary>
    /// The metadata of the aggregated item.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Metadata { get; init; }
}