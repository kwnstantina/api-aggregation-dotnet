using System.ComponentModel.DataAnnotations;

namespace ApiAggregator.Api.Models;

public enum SortOrder
{
    Asc,
    Desc
}

public enum SortBy
{
    Date,
    Relevance
}

/// <summary>Query-string parameters of GET /api/aggregation.</summary>
public sealed class AggregationQuery : IValidatableObject
{
    public SortBy SortBy { get; set; } = SortBy.Date;
    public SortOrder Order { get; set; } = SortOrder.Desc;

    /// <summary>Maximum number of items to return.</summary>
    [Range(1, 100)]
    public int Limit { get; set; } = 20;
    /// <summary>Search term sent to the news and GitHub APIs.</summary>
    [StringLength(100, MinimumLength = 1)]
    public string Search { get; set; } = "dotnet";

    /// <summary>Location sent to the weather API.</summary>
    [StringLength(100, MinimumLength = 1)]
    public string Location { get; set; } = "Athens";

    /// <summary>Only call sources of this category: weather, news or repositories.</summary>
    public string? Category { get; set; }
    public DateTimeOffset? From { get; set; }
    public DateTimeOffset? To { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        
        if (From is not null && To is not null && From > To)
        {
            yield return new ValidationResult("'from' must be earlier than 'to'", [nameof(From), nameof(To)] );
        }
    }
}