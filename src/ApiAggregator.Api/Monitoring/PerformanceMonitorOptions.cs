namespace ApiAggregator.Api.Monitoring;

public sealed class PerformanceMonitorOptions
{
    public const string SectionName = "PerformanceMonitor";
    /// <summary>How often the background service checks the statistics.</summary>
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromMinutes(1);
    /// <summary>The "recent" window compared with the overall average.</summary>
    public TimeSpan RecentWindow { get; set; } = TimeSpan.FromMinutes(5);
    /// <summary>0.5 = flag an API when its recent average is more than 50% above its overall average.</summary>
    public double AnomalyThreshold { get; set; } = 0.5;
    /// <summary>Ignore windows with fewer requests than this, so one slow call is not an anomaly.</summary>
    public int MinimumRequests { get; set; } = 3;
}