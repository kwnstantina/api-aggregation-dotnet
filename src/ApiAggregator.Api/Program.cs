using ApiAggregator.Api.Providers;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();


builder.Services.Configure<ProviderOptions.GitHubOptions>(
    builder.Configuration.GetSection(ProviderOptions.GitHubOptions.SectionName));
builder.Services.Configure<ProviderOptions.NewsOptions>(
    builder.Configuration.GetSection(ProviderOptions.NewsOptions.SectionName));
builder.Services.Configure<ProviderOptions.WeatherOptions>(
    builder.Configuration.GetSection(ProviderOptions.WeatherOptions.SectionName));

builder.Services.AddHttpClient<IExternalApiProvider, GitHubProvider>((sp, http) =>
{
    var opts = sp.GetRequiredService<IOptions<ProviderOptions.GitHubOptions>>().Value;
    http.BaseAddress = new Uri(opts.BaseUrl);
    http.DefaultRequestHeaders.Add(HeaderNames.Accept, "application/vnd.github+json");
    http.DefaultRequestHeaders.Add(HeaderNames.UserAgent, "ApiAggregator"); // το GitHub απαιτεί User-Agent
});

builder.Services.AddHttpClient<IExternalApiProvider, HackerNewsProvider>((sp, http) =>
{
    var opts = sp.GetRequiredService<IOptions<ProviderOptions.NewsOptions>>().Value;
    http.BaseAddress = new Uri(opts.BaseUrl);
});

// Το WeatherProvider χρησιμοποιεί απόλυτα URLs (GeocodingUrl/ForecastUrl), δεν χρειάζεται BaseAddress
builder.Services.AddHttpClient<IExternalApiProvider, WeatherProvider>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
