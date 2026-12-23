using Ggg.Core;

namespace Ggg.Core.Tests;

public class CandleBuilderTests
{
    private static DateTime Utc(int day, int hour) =>
        new(2026, 12, day, hour, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void BuildDaily_AggregatesOpenHighLowClose()
    {
        var points = new[]
        {
            new PricePoint(Utc(22, 1), 10m, 100m),
            new PricePoint(Utc(22, 2), 12m, 200m),
            new PricePoint(Utc(22, 3), 9m, 300m),
            new PricePoint(Utc(22, 4), 11m, 400m),
            new PricePoint(Utc(23, 1), 20m, 50m)
        };

        var candles = CandleBuilder.BuildDaily(points);

        Assert.Equal(2, candles.Count);
        var c = candles[0];
        Assert.Equal(Utc(22, 0), c.PeriodStartUtc);
        Assert.Equal(10m, c.Open);
        Assert.Equal(12m, c.High);
        Assert.Equal(9m, c.Low);
        Assert.Equal(11m, c.Close);
        Assert.Equal(250m, c.VolumeAvg);
        Assert.Equal(400m, c.VolumeClose);
        Assert.Equal(4, c.PointCount);
        Assert.Equal(20m, candles[1].Open);
    }

    [Fact]
    public void BuildDaily_UsesTimeOrderNotInputOrder()
    {
        var points = new[]
        {
            new PricePoint(Utc(22, 5), 7m, 1m),
            new PricePoint(Utc(22, 1), 5m, 1m)
        };

        var c = CandleBuilder.BuildDaily(points).Single();

        Assert.Equal(5m, c.Open);
        Assert.Equal(7m, c.Close);
    }

    [Fact]
    public void BuildDaily_EmptyInput_ReturnsEmpty()
    {
        Assert.Empty(CandleBuilder.BuildDaily([]));
    }

    [Theory]
    [InlineData(23, 21)]
    [InlineData(27, 21)]
    [InlineData(28, 28)]
    public void PeriodStart_Weekly_StartsOnMonday(int day, int expectedDay)
    {
        var start = CandleBuilder.PeriodStart(Utc(day, 13), OhlcInterval.Weekly);

        Assert.Equal(Utc(expectedDay, 0), start);
        Assert.Equal(DayOfWeek.Monday, start.DayOfWeek);
    }

    [Fact]
    public void BuildWeekly_CombinesDailyCandles()
    {
        var daily = new[]
        {
            new Candle(Utc(21, 0), 10m, 15m, 8m, 12m, 100m, 110m, 24),
            new Candle(Utc(22, 0), 12m, 14m, 11m, 13m, 200m, 210m, 24),
            new Candle(Utc(28, 0), 13m, 16m, 12m, 15m, 300m, 310m, 24)
        };

        var weekly = CandleBuilder.BuildWeekly(daily);

        Assert.Equal(2, weekly.Count);
        var w = weekly[0];
        Assert.Equal(Utc(21, 0), w.PeriodStartUtc);
        Assert.Equal(10m, w.Open);
        Assert.Equal(15m, w.High);
        Assert.Equal(8m, w.Low);
        Assert.Equal(13m, w.Close);
        Assert.Equal(150m, w.VolumeAvg);
        Assert.Equal(210m, w.VolumeClose);
        Assert.Equal(48, w.PointCount);
        Assert.Equal(Utc(28, 0), weekly[1].PeriodStartUtc);
    }
}
