using System.Net;
using ApiAggregator.Api.Models;
using ApiAggregator.Api.Providers;
using ApiAggregator.Tests.Fakes;
using Microsoft.Extensions.Options;
namespace ApiAggregator.Tests;

public sealed class ProviderParsingTests
{
    private static HttpClient ClientFor(StubHttpMessageHandler handler,string? baseUrl = null) =>

    new(handler)
    {
        BaseAddress = baseUrl is null ? null : new

    Uri(baseUrl)
    };
    [Fact]
    public async Task News_maps_hits_to_items()
    {
        const string json = """
{"hits":[

{"objectID":"1","title":"First","url":"https://a.example","author":"ann","points":120,"created_at":"2026-03-01T10:00:00Z"},
{"objectID":"2","title":"Ask HN: no url","url":null,"author":"bob","points":5,"created_at":"2026-03-02T10:00:00Z"}
]}
""";
        var handler = new StubHttpMessageHandler(_ =>

        StubHttpMessageHandler.Json(json));

        var provider = new HackerNewsProvider(ClientFor(handler, "https://hn.test/"),

        Options.Create(new ProviderOptions.NewsOptions { MaxResults = 20 }));

        var items = await provider.FetchAsync(new AggregationQuery
        {
            Search =
        "c# async"
        }, CancellationToken.None);
        Assert.Equal(2, items.Count);
        Assert.Equal("First", items[0].Title);
        Assert.Equal(1.0, items[0].Relevance);
        Assert.True(items[1].Relevance < items[0].Relevance);
        Assert.Equal(new Uri("https://news.ycombinator.com/item?id=2"), items[1].Url);
        Assert.Equal(new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero),

        items[0].Date);

        Assert.Contains("query=c%23%20async",

        handler.Requests[0].AbsoluteUri); // search term is URL-encoded
    }
    [Fact]
    public async Task GitHub_maps_repositories_to_items()
    {
        const string json = """
{"items":
[{"full_name":"dotnet/runtime","html_url":"https://github.com/dotnet/runtime"
,"description":"The runtime",
"language":"C#","stargazers_count":15000,"pushed_at":"2026-05-01T08:00:00Z"}]}
""";
        var handler = new StubHttpMessageHandler(_ =>

        StubHttpMessageHandler.Json(json));

        var provider = new GitHubProvider(ClientFor(handler,
        "https://github.test/"), Options.Create(new ProviderOptions.GitHubOptions { MaxResults = 20 }));
        var item = Assert.Single(await provider.FetchAsync(new

        AggregationQuery(), CancellationToken.None));
        Assert.Equal("dotnet/runtime", item.Title);
        Assert.Equal("repositories", item.Category);
        Assert.Equal("15000", item.Metadata!["stars"]);
        Assert.Equal(new Uri("https://github.com/dotnet/runtime"), item.Url);
    }
    [Fact]
    public async Task
    Weather_looks_up_the_city_then_reads_the_current_weather()
    {
        var handler = new StubHttpMessageHandler(request =>
        request.RequestUri!.Host.StartsWith("geo")

        ? StubHttpMessageHandler.Json("""{"results":[{"name":"Athens","country":"Greece","latitude":37.98,"longitude":23.73}]}""")
        : StubHttpMessageHandler.Json("""{"current":{"time":1796378400,"temperature_2m":15.3,"wind_speed_10m":12.0,"weather_code":0}}"""))
        ;
        var options = Options.Create(new ProviderOptions.WeatherOptions
        {
            GeocodingUrl
        = "https://geo.test/search",
            ForecastUrl = "https://forecast.test/v1"
        });
        var provider = new WeatherProvider(ClientFor(handler), options);
        var item = Assert.Single(await provider.FetchAsync(new AggregationQuery
        { Location = "Athens" }, CancellationToken.None));
        Assert.Equal("Athens, Greece: 15.3 °C, clear sky", item.Title);
        Assert.Equal(new DateTimeOffset(2026, 12, 4, 10, 0, 0,

        TimeSpan.Zero), item.Date);

        Assert.Contains("latitude=37.98", handler.Requests[1].Query);
    }
    [Fact]
    public async Task Weather_returns_nothing_for_an_unknown_city()
    {
        var handler = new StubHttpMessageHandler(_ =>

        StubHttpMessageHandler.Json("""{"generationtime_ms":0.5}"""));
        var provider = new WeatherProvider(ClientFor(handler), Options.Create(new
        ProviderOptions.WeatherOptions
        { GeocodingUrl = "https://geo.test/search" }));

        var items = await provider.FetchAsync(new AggregationQuery
        {
            Location =
        "Nowhere"
        }, CancellationToken.None);
        Assert.Empty(items);
        Assert.Single(handler.Requests); // no forecast call
    }
    [Fact]
    public async Task
    A_server_error_is_thrown_so_the_aggregator_can_fall_back()
    {
        var handler = new StubHttpMessageHandler(_ => new
        HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        var provider = new HackerNewsProvider(ClientFor(handler, "https://hn.test/"),

        Options.Create(new ProviderOptions.NewsOptions { MaxResults = 20 }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
        provider.FetchAsync(new AggregationQuery(), CancellationToken.None));
    }
}