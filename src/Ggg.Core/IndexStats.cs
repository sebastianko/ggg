namespace Ggg.Core;

public static class IndexStats
{
    // Percent change between the first and last point; null when the span is shorter than minSpan
    // or the first value is not positive.
    public static decimal? ChangePercent(IReadOnlyList<PointDto> orderedPoints, TimeSpan minSpan)
    {
        if (orderedPoints.Count < 2) return null;

        var first = orderedPoints[0];
        var last = orderedPoints[^1];
        if (last.TimeUtc - first.TimeUtc < minSpan || first.Value <= 0) return null;

        return Math.Round((last.Value - first.Value) / first.Value * 100, 2);
    }

    // Sample standard deviation of log returns between consecutive values; null with fewer than 2 returns.
    public static double? LogReturnStdDev(IReadOnlyList<decimal> values)
    {
        var returns = new List<double>();
        for (var i = 1; i < values.Count; i++)
        {
            if (values[i - 1] > 0 && values[i] > 0)
                returns.Add(Math.Log((double)(values[i] / values[i - 1])));
        }

        if (returns.Count < 2) return null;

        var mean = returns.Average();
        var variance = returns.Sum(r => (r - mean) * (r - mean)) / (returns.Count - 1);
        return Math.Sqrt(variance);
    }
}
