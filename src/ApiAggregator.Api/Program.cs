using ApiAggregator.Api.Providers;
using ApiAggregator.Api.Services;
using ApiAggregator.Api.Statistics;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Configure provider options from configuration sections
AddProviderOptions<ProviderOptions.GitHubOptions>(
    builder.Services,
    builder.Configuration,
    ProviderOptions.GitHubOptions.SectionName,
    options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _)
        && options.MaxResults > 0,
    "Provider:GitHub requires an absolute BaseUrl and a positive MaxResults.");

AddProviderOptions<ProviderOptions.NewsOptions>(
    builder.Services,
    builder.Configuration,
    ProviderOptions.NewsOptions.SectionName,
    options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _)
        && options.MaxResults > 0,
    "Provider:News requires an absolute BaseUrl and a positive MaxResults.");

AddProviderOptions<ProviderOptions.WeatherOptions>(
    builder.Services,
    builder.Configuration,
    ProviderOptions.WeatherOptions.SectionName,
    options => Uri.TryCreate(options.GeocodingUrl, UriKind.Absolute, out _)
        && Uri.TryCreate(options.ForecastUrl, UriKind.Absolute, out _),
    "Provider:Weather requires absolute GeocodingUrl and ForecastUrl values.");

AddProviderOptions<AggregationOptions>(
    builder.Services,
    builder.Configuration,
    AggregationOptions.SectionName,
    options => options.CacheDuration > TimeSpan.Zero
        && options.StaleDataDuration > TimeSpan.Zero,
    "Aggregation durations must be greater than zero.");

AddProviderOptions<StatisticsOptions>(
    builder.Services,
    builder.Configuration,
    StatisticsOptions.SectionName,
    options => options.FastThresholdMs > 0
        && options.SlowThresholdMs > 0
        && options.SampleRetention > TimeSpan.Zero,
    "Statistics thresholds and sample retention must be greater than zero.");


// Register external API providers with typed HttpClients
builder.Services.AddExternalApiProvider<WeatherProvider>(WeatherProvider.Name);
builder.Services.AddExternalApiProvider<GitHubProvider>(
    GitHubProvider.Name,
    (sp, client) =>
    {
        var options = sp.GetRequiredService<IOptions<ProviderOptions.GitHubOptions>>().Value;
        client.BaseAddress = new Uri(options.BaseUrl);
        client.DefaultRequestHeaders.Add(HeaderNames.Accept, "application/vnd.github+json");
    });

builder.Services.AddExternalApiProvider<HackerNewsProvider>(
    HackerNewsProvider.Name,
    (sp, client) =>
    {
        var options = sp.GetRequiredService<IOptions<ProviderOptions.NewsOptions>>().Value;
        client.BaseAddress = new Uri(options.BaseUrl);
    });

builder.Services.AddScoped<IAggregationService, AggregationService>();

// Each cache entry has Size = 1, so at most 1,000 provider results are kept in memory.
builder.Services.AddMemoryCache(cache => cache.SizeLimit = 1_000);
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();



static void AddProviderOptions<TOptions>(
    IServiceCollection services,
    IConfiguration configuration,
    string sectionName,
    Func<TOptions, bool> validation,
    string failureMessage)
    where TOptions : class
{
    services.AddOptions<TOptions>()
        .Bind(configuration.GetSection(sectionName))
        .Validate(validation, failureMessage)
        .ValidateOnStart();
}