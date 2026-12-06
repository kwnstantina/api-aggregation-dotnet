using ApiAggregator.Api.Services;
using ApiAggregator.Api.Models;
using ApiAggregator.Api.Providers;
using ApiAggregator.Tests.Fakes;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using static ApiAggregator.Tests.Fakes.TestItems;
namespace ApiAggregator.Tests;

public sealed class AggregationServiceTests
{
    private static readonly DateTimeOffset Day1 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Day2 = Day1.AddDays(1);
    private static readonly DateTimeOffset Day3 = Day1.AddDays(2);
    private readonly MemoryCache _cache = new(new MemoryCacheOptions
    {
        SizeLimit = 1_000
    });
    private AggregationService CreateService(AggregationOptions? options,
    params IExternalApiProvider[] providers) => new(providers, _cache, Options.Create(options ?? new

    AggregationOptions()), TimeProvider.System,
    NullLogger<AggregationService>.Instance);
    private AggregationService CreateService(params IExternalApiProvider[]
    providers) => CreateService(null, providers);
    [Fact]
    public async Task Combines_items_from_every_provider()
    {
        var service = CreateService(
        FakeProvider.Returning("news", Item("news", "A", Day1)),
        FakeProvider.Returning("github", Item("github", "B", Day2),

        Item("github", "C", Day3)));

        var result = await service.AggregateAsync(new AggregationQuery(),

        CancellationToken.None);

        Assert.Equal(3, result.TotalItems);
        Assert.All(result.Providers, status => Assert.Equal(ProviderState.Live,

        status.State));
    }
    [Fact]
    public async Task Category_filter_skips_other_providers_entirely()
    {
        var news = FakeProvider.Returning("news", Item("news", "A", Day1));
        var github = FakeProvider.Returning("github", Item("github", "B",

        Day1));

        var service = CreateService(news, github);
        var result = await service.AggregateAsync(new AggregationQuery
        {
            Category = "NEWS"
        }, CancellationToken.None);

        Assert.Equal("A", Assert.Single(result.Items).Title);
        Assert.Equal(0, github.CallCount); // not called at all
    }
    [Fact]
    public async Task Sorts_by_date_newest_first_by_default()
    {
        var service = CreateService(FakeProvider.Returning("news",
        Item("news", "old", Day1), Item("news", "newest", Day3),

        Item("news", "middle", Day2)));

        var result = await service.AggregateAsync(new AggregationQuery(),

        CancellationToken.None);

        Assert.Equal(["newest", "middle", "old"], result.Items.Select(i =>

        i.Title));
    }
    [Theory]
    [InlineData(SortOrder.Desc, new[] { "high", "mid", "low" })]
    [InlineData(SortOrder.Asc, new[] { "low", "mid", "high" })]
    public async Task Sorts_by_relevance(SortOrder order, string[]
    expected)
    {
        var service = CreateService(FakeProvider.Returning("news",
        Item("news", "mid", Day1, 0.5), Item("news", "high", Day1, 0.9),

        Item("news", "low", Day1, 0.1)));

        var result = await service.AggregateAsync(
        new AggregationQuery
        {
            SortBy = SortBy.Relevance,
            Order =

        order
        }, CancellationToken.None);

        Assert.Equal(expected, result.Items.Select(i => i.Title));
    }
    [Fact]
    public async Task Filters_by_date_range()
    {
        var service = CreateService(FakeProvider.Returning("news",
        Item("news", "day1", Day1), Item("news", "day2", Day2),

        Item("news", "day3", Day3)));

        var result = await service.AggregateAsync(new AggregationQuery
        {
            From

        = Day2,
            To = Day2
        }, CancellationToken.None);
        Assert.Equal("day2", Assert.Single(result.Items).Title);
    }
    [Fact]
    public async Task Limit_cuts_the_list_but_total_counts_every_match()
    {
        var service = CreateService(FakeProvider.Returning("news",
        Item("news", "1", Day1), Item("news", "2", Day2), Item("news",

        "3", Day3)));
        var result = await service.AggregateAsync(new AggregationQuery
        {
            Limit = 2
        }, CancellationToken.None);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(3, result.TotalItems);
    }
    [Fact]
    public async Task A_failing_provider_does_not_break_the_response()
    {
        var service = CreateService(
        FakeProvider.Returning("news", Item("news", "A", Day1)),
        FakeProvider.Failing("github"));
        var result = await service.AggregateAsync(new AggregationQuery(),

        CancellationToken.None);

        Assert.Equal("A", Assert.Single(result.Items).Title);
        var github = Assert.Single(result.Providers, s => s.Provider ==
        "github");
        Assert.Equal(ProviderState.Failed, github.State);
        Assert.NotNull(github.Error);
    }
    [Fact]
    public async Task Second_identical_request_is_served_from_cache()
    {
        var news = FakeProvider.Returning("news", Item("news", "A", Day1));
        var service = CreateService(news);
        await service.AggregateAsync(new AggregationQuery
        {
            Search = "dotnet"
        }, CancellationToken.None);
        var second = await service.AggregateAsync(new AggregationQuery
        {

            Search = "DotNet "
        }, CancellationToken.None);
        Assert.Equal(1, news.CallCount);
        Assert.Equal(ProviderState.Cached,
        Assert.Single(second.Providers).State);
    }
    [Fact]
    public async Task
    Falls_back_to_the_last_good_data_when_the_provider_fails()
    {
        var fail = false;
        var news = new FakeProvider("news", "news", (_, _) => fail
        ? throw new HttpRequestException("Simulated outage")
        : Task.FromResult<IReadOnlyList<AggregatedItem>>([Item("news",

"A", Day1)]));
        // Fresh copy expires almost at once; the fallback copy lives for an hour.

        var options = new AggregationOptions
        {
            CacheDuration =

        TimeSpan.FromMilliseconds(1),
            StaleDataDuration = TimeSpan.FromHours(1)
        };

        var service = CreateService(options, news);
        await service.AggregateAsync(new AggregationQuery(),

        CancellationToken.None);

        await Task.Delay(50); // let the fresh copy expire
        fail = true;
        var result = await service.AggregateAsync(new AggregationQuery(),

        CancellationToken.None);

        Assert.Equal(2, news.CallCount);
        Assert.Equal("A", Assert.Single(result.Items).Title);
        Assert.Equal(ProviderState.Stale, Assert.Single(result.Providers).State);
    }
    [Fact]
    public async Task Calls_providers_in_parallel()
    {
        // Each provider waits until both have started; sequential execution would time out.
        var bothStarted = new

        TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var started = 0;
        async Task<IReadOnlyList<AggregatedItem>>
        WaitForTheOther(AggregationQuery _, CancellationToken __)

        {
            if (Interlocked.Increment(ref started) == 2)
            {
                bothStarted.SetResult();
            }
            await bothStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            return [];
        }
        var service = CreateService(new FakeProvider("news", "news",
        WaitForTheOther), new FakeProvider("github", "github", WaitForTheOther));
        var result = await service.AggregateAsync(new AggregationQuery(),

        CancellationToken.None);

        Assert.All(result.Providers, status => Assert.Equal(ProviderState.Live,

        status.State));
    }
    [Fact]
    public async Task Cancellation_by_the_caller_is_not_swallowed()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var news = new FakeProvider("news", "news", (_, token) =>
        Task.FromCanceled<IReadOnlyList<AggregatedItem>>(token));

        var service = CreateService(news);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>

        service.AggregateAsync(new AggregationQuery(), cts.Token));
    }
}