namespace TrainLab.Modules.Activities.Browsing;

/// <summary>
/// Picks at most maxPoints evenly spaced items, always keeping the first and last.
/// A 3-hour ride has ~10 000 samples; a chart doesn't need more than ~1 000.
/// </summary>
public static class Downsampler
{
    public static IReadOnlyList<T> Take<T>(IReadOnlyList<T> items, int maxPoints)
    {
        if (maxPoints < 2)
            throw new ArgumentOutOfRangeException(nameof(maxPoints), "Need at least 2 points.");
        if (items.Count <= maxPoints)
            return items;

        var result = new List<T>(maxPoints);
        var step = (items.Count - 1) / (double)(maxPoints - 1);
        for (var i = 0; i < maxPoints; i++)
        {
            result.Add(items[(int)Math.Round(i * step, MidpointRounding.AwayFromZero)]);
        }
        return result;
    }
}
