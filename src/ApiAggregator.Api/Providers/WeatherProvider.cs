using System.Globalization;
using System.Text.Json.Serialization;
using ApiAggregator.Api.Models;
using Microsoft.Extensions.Options;

namespace ApiAggregator.Api.Providers;

/// <summary>Current weather for a location from Open-Meteo (no key needed): geocode the name, then fetch the forecast.</summary>
public sealed class WeatherProvider : IExternalApiProvider
{
    public const string Name = "OpenMeteo";

    private readonly HttpClient _http;
    private readonly ProviderOptions.WeatherOptions _options;

    public WeatherProvider(HttpClient http, IOptions<ProviderOptions.WeatherOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public string ProviderName => Name;
    public string Category => "weather";

    public async Task<IReadOnlyList<AggregatedItem>> FetchAsync(
        AggregationQuery query, CancellationToken cancellationToken)
    {
        var place = await GeocodeAsync(query.Location, cancellationToken);
        if (place is null)
            return [];   // unknown place is a valid "nothing to show", not a failure

        var current = await GetCurrentWeatherAsync(place, cancellationToken);
        if (current is null)
            return [];

        return [ToItem(place, current, 1.0)];
    }

    private async Task<Place?> GeocodeAsync(string location, CancellationToken ct)
    {
        var uri = _options.GeocodingUrl + QueryString.Create(
                      new KeyValuePair<string, string?>[]
                      {
                          new("name", location),
                          new("count", "1"),
                          new("language", "en"),
                      }).ToUriComponent();

        var response = await _http.GetFromJsonAsync<GeocodingResponse>(uri, ct);
        return response?.Results?.FirstOrDefault();
    }

    private async Task<CurrentWeather?> GetCurrentWeatherAsync(Place place, CancellationToken ct)
    {
        var uri = _options.ForecastUrl + QueryString.Create(
        new KeyValuePair<string, string?>[]
        {
            new("latitude", Invariant(place.Latitude)),
            new("longitude", Invariant(place.Longitude)),
            new("current", "temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m,weather_code"),
            new("timezone", "UTC"),
            new("timeformat", "unixtime"),
        }).ToUriComponent();

        var response = await _http.GetFromJsonAsync<ForecastResponse>(uri, ct);
        return response?.Current ?? throw new InvalidOperationException("Open-Meteo returned no current weather.");
    }

    private AggregatedItem ToItem(Place place, CurrentWeather now,double relevance)
    {
        var condition = WmoCodes.Describe(now.WeatherCode);
        var placeName = place.Country is null ? place.Name : $"{place.Name}, {place.Country}";

        return new AggregatedItem
        {
            Id = $"weather:{place.Id}",
            Provider = ProviderName,
            Category = Category,
            Title = string.Create(CultureInfo.InvariantCulture, $"{placeName}: {now.Temperature:0.#} °C, {condition}"),
            Description = string.Create(CultureInfo.InvariantCulture,
                $"Feels like {now.ApparentTemperature:0.#} °C · humidity {now.Humidity}% · wind {now.WindSpeed:0.#} km/h"),
            Url = new Uri($"https://www.windy.com/{Invariant(place.Latitude)}/{Invariant(place.Longitude)}"),
            Date = DateTimeOffset.FromUnixTimeSeconds(now.Time),
            Relevance = relevance,   // single item per request: always the "best" from this provider
            Metadata = new Dictionary<string, string>
            {
                ["temperatureC"] = Invariant(now.Temperature),
                ["apparentTemperatureC"] = Invariant(now.ApparentTemperature),
                ["humidityPercent"] = now.Humidity.ToString(),
                ["windKmh"] = Invariant(now.WindSpeed),
                ["weatherCode"] = now.WeatherCode.ToString(),
                ["condition"] = condition,
                ["latitude"] = Invariant(place.Latitude),
                ["longitude"] = Invariant(place.Longitude),
            },
        };
    }

    // Open-Meteo rejects "37,98"; every number that goes into a URL passes through here.
    private static string Invariant(double value) => value.ToString(CultureInfo.InvariantCulture);

    private sealed class GeocodingResponse
    {
        [JsonPropertyName("results")] public List<Place>? Results { get; init; }
    }

    private sealed class Place
    {
        [JsonPropertyName("id")]        public long Id { get; init; }
        [JsonPropertyName("name")]      public string Name { get; init; } = "";
        [JsonPropertyName("country")]   public string? Country { get; init; }
        [JsonPropertyName("latitude")]  public double Latitude { get; init; }
        [JsonPropertyName("longitude")] public double Longitude { get; init; }
    }

    private sealed class ForecastResponse
    {
        [JsonPropertyName("current")] public CurrentWeather? Current { get; init; }
    }

    private sealed class CurrentWeather
    {
        [JsonPropertyName("time")]                 public long Time { get; init; }
        [JsonPropertyName("temperature_2m")]       public double Temperature { get; init; }
        [JsonPropertyName("apparent_temperature")] public double ApparentTemperature { get; init; }
        [JsonPropertyName("relative_humidity_2m")] public int Humidity { get; init; }
        [JsonPropertyName("wind_speed_10m")]       public double WindSpeed { get; init; }
        [JsonPropertyName("weather_code")]         public int WeatherCode { get; init; }
    }
}

/// <summary>WMO 4677 weather interpretation codes, as documented by Open-Meteo but sampling.</summary>
internal static class WmoCodes
{

    private static readonly (int From, int To, string Label)[] Ranges =
    [
        (0, 0, "clear sky"),
        (1, 1, "mainly clear"),
        (2, 2, "partly cloudy"),
        (3, 3, "overcast"),
        (45, 48, "fog"),
        (51, 57, "drizzle"),
        (61, 67, "rain"),
        (71, 77, "snow"),
        (80, 82, "rain showers"),
        (85, 86, "snow showers"),
        (95, 99, "thunderstorm"),
    ];

    public static string Describe(int code)
    {
        foreach (var (from, to, label) in Ranges)
            if (code >= from && code <= to) return label;

        return "mixed conditions";
    }
}