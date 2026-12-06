using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ApiAggregator.Api.Auth;
using ApiAggregator.Api.Monitoring;
using ApiAggregator.Api.Providers;
using ApiAggregator.Api.Services;
using ApiAggregator.Api.Statistics;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(json => json.JsonSerializerOptions.Converters.Add(new
        JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(openApi => openApi.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();


// --- Shared infrastructure ---
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddMemoryCache(cache => cache.SizeLimit = 1_000); // at most 1,000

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

AddProviderOptions<PerformanceMonitorOptions>(
    builder.Services,
    builder.Configuration,
    PerformanceMonitorOptions.SectionName,
    options => options.CheckInterval > TimeSpan.Zero
        && options.RecentWindow > TimeSpan.Zero
        && options.AnomalyThreshold > 0
        && options.MinimumRequests > 0,
    "Performance monitor options must be greater than zero.");

AddProviderOptions<JwtOptions>(
    builder.Services,
    builder.Configuration,
    JwtOptions.SectionName,
    options => !string.IsNullOrWhiteSpace(options.Issuer)
        && !string.IsNullOrWhiteSpace(options.Audience)
        && !string.IsNullOrWhiteSpace(options.SigningKey)
        && options.SigningKey.Length >= 32
        && options.ExpiryMinutes > 0
        && !string.IsNullOrWhiteSpace(options.DemoUser)
        && !string.IsNullOrWhiteSpace(options.DemoPassword),
    "Jwt options are invalid.");

// --- Statistics and the background anomaly monitor ---
builder.Services.AddSingleton<IApiStatisticsStore, InMemoryApiStatisticsStore>();
builder.Services.AddSingleton<PerformanceAnomalyDetector>();
builder.Services.AddHostedService<PerformanceMonitorService>();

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


// --- JWT authentication ---
var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
builder.Services.AddOptions<JwtOptions>().Bind(jwtSection).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddSingleton<TokenService>();

var jwt = jwtSection.Get<JwtOptions>() ?? new JwtOptions();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(bearer => bearer.TokenValidationParameters = new
    TokenValidationParameters
{
    ValidateIssuer = true,
    ValidIssuer = jwt.Issuer,
    ValidateAudience = true,
    ValidAudience = jwt.Audience,
    ValidateIssuerSigningKey = true,
    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
    ValidateLifetime = true,
    ClockSkew = TimeSpan.FromSeconds(30)
});
builder.Services.AddAuthorization();


var app = builder.Build();

// --- HTTP pipeline ---
app.UseExceptionHandler(); // unhandled exceptions -> 500 ProblemDetails,
app.UseStatusCodePages(); // empty 401/404 responses -> ProblemDetails
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // /openapi/v1.json
    app.MapScalarApiReference(); // /scalar/v1
}
app.UseHttpsRedirection();
app.UseAuthentication();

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