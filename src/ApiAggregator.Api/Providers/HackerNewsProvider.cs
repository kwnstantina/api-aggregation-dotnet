using System.Text.Json.Serialization;
using ApiAggregator.Api.Models;
using Microsoft.Extensions.Options;

namespace ApiAggregator.Api.Providers;
public sealed class HackerNewsProvider : IExternalApiProvider
{
    public const string Name = "HackerNews";

    private readonly HttpClient _http;
    private readonly ProviderOptions.NewsOptions _options;

    public HackerNewsProvider(HttpClient http, IOptions<ProviderOptions.NewsOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public string ProviderName => Name;
    public string Category => "news";

    public async Task<IReadOnlyList<AggregatedItem>> FetchAsync(AggregationQuery query, CancellationToken cancellationToken)
    {
       var response = await _http.GetFromJsonAsync<SearchResponse>(
       BuildRequestUri(query), cancellationToken);
       var hits = response?.Hits ?? throw new InvalidOperationException("Hacker News returned an empty response body.");

        return hits.Select((hit, index) => ToItem(hit, Ranking.FromRank(index, hits.Count))).ToList();
    }

    private string BuildRequestUri(AggregationQuery query)
    {
          var qs = QueryString.Create(
              new KeyValuePair<string, string?>[]
              {
                new("query", query.Search),
                new("tags", "story"),
                new("hitsPerPage", _options.MaxResults.ToString()),
          });
          
        var filters = new List<string>(2);
        if (query.From is { } from) filters.Add($"created_at_i>={from.ToUnixTimeSeconds()}");
        if (query.To is { } to) filters.Add($"created_at_i<={to.ToUnixTimeSeconds()}");
        if (filters.Count > 0)
            qs = qs.Add("numericFilters", string.Join(',', filters));

        return "search" + qs.ToUriComponent();

    }

    private AggregatedItem ToItem(Hit hit, double relevance) => new()
    {
        Id = $"hn:{hit.ObjectId}",
        Provider = ProviderName,
        Category = Category,
        Title = string.IsNullOrWhiteSpace(hit.Title) ? "(untitled)" : hit.Title,
        Description = $"{hit.Points ?? 0} points · {hit.CommentCount ?? 0} comments · by {hit.Author ?? "unknown"}",
        Url = hit.Url ?? new Uri($"https://news.ycombinator.com/item?id={hit.ObjectId}"),
        Date = hit.CreatedAt,
        Relevance = relevance,
        Metadata = new Dictionary<string, string>
        {
            ["points"] = (hit.Points ?? 0).ToString(),
            ["comments"] = (hit.CommentCount ?? 0).ToString(),
            ["author"] = hit.Author ?? string.Empty,
            ["discussion"] = $"https://news.ycombinator.com/item?id={hit.ObjectId}",
        },
    };
    private sealed class SearchResponse
    {
        [JsonPropertyName("hits")] public List<Hit> Hits { get; init; } = [];
    }

    private sealed class Hit
    {
        [JsonPropertyName("objectID")] public string ObjectId { get; init; } = "";
        [JsonPropertyName("title")] public string? Title { get; init; }
        [JsonPropertyName("url")] public Uri? Url { get; init; }
        [JsonPropertyName("author")] public string? Author { get; init; }
        [JsonPropertyName("points")] public int? Points { get; init; }
        [JsonPropertyName("num_comments")] public int? CommentCount { get; init; }
        [JsonPropertyName("created_at")] public DateTimeOffset CreatedAt { get; init; }
    }

}
