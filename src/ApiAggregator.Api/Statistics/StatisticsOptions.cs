namespace ApiAggregator.Api.Statistics;
public sealed class StatisticsOptions
{
public const string SectionName = "Statistics";
/// <summary>Calls faster than this are "fast".</summary>
public double FastThresholdMs { get; set; } = 100;
/// <summary>Calls slower than this are "slow"; everything in between is "average".</summary>
public double SlowThresholdMs { get; set; } = 200;
/// <summary>How long individual samples are kept, for "last N minutes" averages.</summary>
public TimeSpan SampleRetention { get; set; } = TimeSpan.FromMinutes(15);
}