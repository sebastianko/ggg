namespace Ggg.Core;

public enum OhlcInterval
{
    Daily = 1,
    Weekly = 2
}

public record PricePoint(DateTime TimeUtc, decimal Price, decimal Volume);

public record Candle(
    DateTime PeriodStartUtc,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    decimal VolumeAvg,
    decimal VolumeClose,
    int PointCount);

public static class CandleBuilder
{
    // Period boundaries are UTC. Weeks start on Monday.
    public static DateTime PeriodStart(DateTime t, OhlcInterval interval)
    {
        var day = DateTime.SpecifyKind(t.Date, DateTimeKind.Utc);
        return interval == OhlcInterval.Weekly
            ? day.AddDays(-(((int)day.DayOfWeek + 6) % 7))
            : day;
    }

    public static List<Candle> BuildDaily(IEnumerable<PricePoint> points) =>
        points
            .OrderBy(p => p.TimeUtc)
            .GroupBy(p => PeriodStart(p.TimeUtc, OhlcInterval.Daily))
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var l = g.ToList();
                return new Candle(
                    g.Key,
                    l[0].Price,
                    l.Max(p => p.Price),
                    l.Min(p => p.Price),
                    l[^1].Price,
                    l.Average(p => p.Volume),
                    l[^1].Volume,
                    l.Count);
            })
            .ToList();

    public static List<Candle> BuildWeekly(IEnumerable<Candle> daily) =>
        daily
            .OrderBy(c => c.PeriodStartUtc)
            .GroupBy(c => PeriodStart(c.PeriodStartUtc, OhlcInterval.Weekly))
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var l = g.ToList();
                var n = l.Sum(c => c.PointCount);
                var avg = n > 0 ? l.Sum(c => c.VolumeAvg * c.PointCount) / n : 0m;
                return new Candle(
                    g.Key,
                    l[0].Open,
                    l.Max(c => c.High),
                    l.Min(c => c.Low),
                    l[^1].Close,
                    avg,
                    l[^1].VolumeClose,
                    n);
            })
            .ToList();
}
