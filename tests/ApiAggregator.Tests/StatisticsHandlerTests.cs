using System.Net;
using ApiAggregator.Api.Statistics;
using ApiAggregator.Tests.Fakes;
using Microsoft.Extensions.Options;
namespace ApiAggregator.Tests;

public sealed class StatisticsHandlerTests
{
    [Theory]
    [InlineData(HttpStatusCode.OK, 0)]
    [InlineData(HttpStatusCode.InternalServerError, 1)]
    public async Task Records_every_call_under_the_api_name(HttpStatusCode
    status, int expectedFailures)
    {
        var store = new InMemoryApiStatisticsStore(Options.Create(new

        StatisticsOptions()), TimeProvider.System);

        var handler = new StatisticsHandler(store, "news",

        TimeProvider.System)

        {
            InnerHandler = new StubHttpMessageHandler(_ => new

            HttpResponseMessage(status))

        };
        using var client = new HttpClient(handler);
        await client.GetAsync("https://example.test/");
        var stats = Assert.Single(store.GetAll());
        Assert.Equal("news", stats.Api);
        Assert.Equal(1, stats.TotalRequests);
        Assert.Equal(expectedFailures, stats.FailedRequests);
    }
}