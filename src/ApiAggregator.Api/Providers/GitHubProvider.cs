using System.Text.Json.Serialization;
using ApiAggregator.Api.Models;
using Microsoft.Extensions.Options;

namespace ApiAggregator.Api.Providers;

/// <summary>GitHub repository search. Works unauthenticated; a token raises the rate limit from 10 to 30 req/min.</summary>
public sealed class GitHubProvider : IExternalApiProvider
{
    public const string Name = "GitHub";

    private readonly HttpClient _http;
    private readonly ProviderOptions.GitHubOptions _options;

    public GitHubProvider(HttpClient http, IOptions<ProviderOptions.GitHubOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public string ProviderName => Name;
    public string Category => "repositories";

    public async Task<IReadOnlyList<AggregatedItem>> FetchAsync(
        AggregationQuery query, CancellationToken cancellationToken)
    {
        var response = await _http.GetFromJsonAsync<SearchResponse>(
            BuildRequestUri(query), cancellationToken);

        var repos = response?.Items ?? throw new InvalidOperationException("GitHub returned an empty response body.");

        return repos
            .Select((repo, index) => ToItem(repo, Ranking.FromRank(index, repos.Count)))
            .ToList();
    }

    private string BuildRequestUri(AggregationQuery query)
    {
        // GitHub puts date filters inside q=, e.g. "dotnet pushed:2024-01-01..2024-06-30".
        var q = query.Search;
        if (query.From is not null || query.To is not null)
        {
            var from = query.From?.ToString("yyyy-MM-dd") ?? "*";
            var to = query.To?.ToString("yyyy-MM-dd") ?? "*";
            q += $" pushed:{from}..{to}";
        }

        var qs = QueryString.Create(
         new KeyValuePair<string, string?>[]
              {
            new("q", q),
            new("per_page", _options.MaxResults.ToString()),
            new("order", query.Order == SortOrder.Asc ? "asc" : "desc"),
        });

        // Omitting "sort" means "best match" – that is GitHub's relevance ranking.
        if (query.SortBy == SortBy.Date)
            qs = qs.Add("sort", "updated");

        return "search/repositories" + qs.ToUriComponent();
    }

    private AggregatedItem ToItem(Repository repo, double relevance) => new()
    {
        Id = $"github:{repo.Id}",
        Provider = ProviderName,
        Category = Category,
        Title = repo.FullName,
        Description = repo.Description,
        Url = repo.HtmlUrl,
        Date = repo.PushedAt,
        Relevance = relevance,
        Metadata = new Dictionary<string, string>
        {
            ["stars"] = repo.Stars.ToString(),
            ["forks"] = repo.Forks.ToString(),
            ["language"] = repo.Language ?? string.Empty,
            ["owner"] = repo.Owner?.Login ?? string.Empty,
            ["topics"] = string.Join(',', repo.Topics),
        },
    };

    private sealed class SearchResponse
    {
        [JsonPropertyName("total_count")] public int TotalCount { get; init; }
        [JsonPropertyName("items")]       public List<Repository> Items { get; init; } = [];
    }

    private sealed class Repository
    {
        [JsonPropertyName("id")]               public long Id { get; init; }
        [JsonPropertyName("full_name")]        public string FullName { get; init; } = "";
        [JsonPropertyName("html_url")]         public Uri? HtmlUrl { get; init; } = null;
        [JsonPropertyName("description")]      public string? Description { get; init; }
        [JsonPropertyName("language")]         public string? Language { get; init; }
        [JsonPropertyName("stargazers_count")] public int Stars { get; init; }
        [JsonPropertyName("forks_count")]      public int Forks { get; init; }
        [JsonPropertyName("topics")]           public List<string> Topics { get; init; } = [];
        [JsonPropertyName("pushed_at")]        public DateTimeOffset PushedAt { get; init; }
        [JsonPropertyName("owner")]            public Owner? Owner { get; init; }
    }

    private sealed class Owner
    {
        [JsonPropertyName("login")] public string Login { get; init; } = "";
    }
}