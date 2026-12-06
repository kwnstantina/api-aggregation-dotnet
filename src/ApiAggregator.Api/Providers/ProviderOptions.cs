namespace ApiAggregator.Api.Providers;

public class ProviderOptions
{
    public class WeatherOptions
    {
        public const string SectionName = "Provider:Weather";

        public string GeocodingUrl { get; set; } = string.Empty;
        public string ForecastUrl { get; set; } = string.Empty;
    }

    public class NewsOptions
    {
        public const string SectionName = "Provider:News";

        public string BaseUrl { get; set; } = string.Empty;
        public int MaxResults { get; set; }
    }

    public class GitHubOptions
    {
        public const string SectionName = "Provider:GitHub";

        public string BaseUrl { get; set; } = string.Empty;
        public int MaxResults { get; set; }
    }
}