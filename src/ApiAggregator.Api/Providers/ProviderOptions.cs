namespace ApiAggregator.Api.Providers;

public  class ProviderOptions
{

    public  class WeatherOptions
    {

        public const string SectionName = "Provider:Weather";

        public string GeocodingUrl { get; set; } = "https://geocoding-api.open-meteo.com/v1/search";

        public string ForecastUrl { get; set; } = "https://api.open-meteo.com/v1/forecast";

    }

    public  class NewsOptions
    {
        public const string SectionName = "Provider:News";
        public string BaseUrl { get; set; } = "https://hn.algolia.com/api/v1/";
        public int MaxResults { get; set; } = 20;
    }
    public  class GitHubOptions
    {
        public const string SectionName = "Provider:GitHub";
        public string BaseUrl { get; set; } = "https://api.github.com/";
        public int MaxResults { get; set; } = 20;

    }
}