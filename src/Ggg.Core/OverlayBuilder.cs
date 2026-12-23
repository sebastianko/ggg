namespace Ggg.Core;

public static class OverlayBuilder
{
    // Turns an indicator series (null during warm-up) into a chart overlay, dropping the null entries.
    public static OverlayDto Build(string name, IReadOnlyList<DateTime> times, IReadOnlyList<decimal?> values)
    {
        var points = new List<PointDto>();
        for (var i = 0; i < times.Count && i < values.Count; i++)
        {
            if (values[i] is { } v) points.Add(new PointDto(times[i], v));
        }

        return new OverlayDto(name, points);
    }
}
