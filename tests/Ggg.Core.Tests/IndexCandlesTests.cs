using Ggg.Core;

namespace Ggg.Core.Tests;

public class IndexCandlesTests
{
    private static DateTime T(int day, int hour) => new(2026, 12, day, hour, 0, 0, DateTimeKind.Utc);

    private static PricePoint P(int day, int hour, decimal value) => new(T(day, hour), value, 0m);

    [Fact]
    public void DailyCandles_FromIndexSeries_HaveOhlcAndIgnoreVolume()
    {
        var series = new[]
        {
            P(22, 0, 100m), P(22, 10, 105m), P(22, 18, 98m), P(22, 23, 102m),
            P(23, 0, 102m), P(23, 12, 110m)
        };

        var candles = CandleBuilder.BuildDaily(series);

        Assert.Equal(2, candles.Count);
        var first = candles[0];
        Assert.Equal(T(22, 0), first.PeriodStartUtc);
        Assert.Equal(100m, first.Open);
        Assert.Equal(105m, first.High);
        Assert.Equal(98m, first.Low);
        Assert.Equal(102m, first.Close);
        Assert.Equal(4, first.PointCount);
        Assert.Equal(0m, first.VolumeAvg);
    }

    [Fact]
    public void WeeklyCandle_MergesDailyCandlesFromMonday()
    {
        var series = new[]
        {
            P(22, 0, 100m), P(22, 10, 105m), P(22, 18, 98m), P(22, 23, 102m),
            P(23, 0, 102m), P(23, 12, 110m)
        };

        var weekly = CandleBuilder.BuildWeekly(CandleBuilder.BuildDaily(series));

        var w = Assert.Single(weekly);
        Assert.Equal(T(21, 0), w.PeriodStartUtc);
        Assert.Equal(100m, w.Open);
        Assert.Equal(110m, w.High);
        Assert.Equal(98m, w.Low);
        Assert.Equal(110m, w.Close);
        Assert.Equal(6, w.PointCount);
    }
}
