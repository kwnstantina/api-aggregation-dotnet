namespace ApiAggregator.Api.Providers;

public static class Ranking
{
    /// <summary>
    /// Turns a result's position in the provider's own ranking into a 0-1 score,
    /// so items from different APIs can be sorted together. First = 1.0.
    /// </summary>
    public static double FromRank(int index, int count) =>
        count <= 1 ? 1.0 : Math.Round(1.0 - (double)index / count, 3);
}
