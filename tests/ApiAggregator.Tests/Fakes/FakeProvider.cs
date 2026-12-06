using ApiAggregator.Api.Models;
using ApiAggregator.Api.Providers;
namespace ApiAggregator.Tests.Fakes;
/// <summary>An external provider whose behaviour each test decides.</summary>
public sealed class FakeProvider(
string name,
string category,
Func<AggregationQuery, CancellationToken,
Task<IReadOnlyList<AggregatedItem>>> fetch) : IExternalApiProvider
{
    private int _callCount;
    public string ProviderName => name;
    public string Category => category;
    public int CallCount => _callCount;
    public Task<IReadOnlyList<AggregatedItem>> FetchAsync(AggregationQuery
    query, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _callCount);
        return fetch(query, cancellationToken);
    }
    public static FakeProvider Returning(string name, params AggregatedItem[]
    items) =>

    new(name, name, (_, _) =>

    Task.FromResult<IReadOnlyList<AggregatedItem>>(items));
    public static FakeProvider Failing(string name) =>
    new(name, name, (_, _) => throw new HttpRequestException("Simulated outage"));
}
public static class TestItems
{
    public static AggregatedItem Item(string provider, string title,
    DateTimeOffset date, double relevance = 0.5) => new()
    {
        Id = $"{provider}:{title}",
        Provider = provider,
        Category = provider,
        Title = title,
        Date = date,
        Relevance = relevance
    };
}