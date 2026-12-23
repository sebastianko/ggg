using Ggg.Core;

namespace Ggg.Core.Tests;

public class OverlayBuilderTests
{
    private static DateTime T(int hour) => new(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc).AddHours(hour);

    [Fact]
    public void Sma_OverlayDropsWarmupPoints()
    {
        var times = new[] { T(0), T(1), T(2) };
        var values = new[] { 1m, 2m, 3m };

        var overlay = OverlayBuilder.Build("SMA 2", times, Indicators.Sma(values, 2));

        Assert.Equal("SMA 2", overlay.Name);
        Assert.Equal(2, overlay.Points.Count);
        Assert.Equal(T(1), overlay.Points[0].TimeUtc);
        Assert.Equal(1.5m, overlay.Points[0].Value);
        Assert.Equal(2.5m, overlay.Points[1].Value);
    }

    [Fact]
    public void Ema_OverlayStartsAfterWarmup()
    {
        var times = new[] { T(0), T(1), T(2) };
        var values = new[] { 10m, 20m, 30m };

        var overlay = OverlayBuilder.Build("EMA 3", times, Indicators.Ema(values, 3));

        var p = Assert.Single(overlay.Points);
        Assert.Equal(T(2), p.TimeUtc);
        Assert.Equal(22.5m, p.Value);
    }

    [Fact]
    public void Build_UsesShorterOfTimesAndValues()
    {
        var times = new[] { T(0), T(1) };
        var values = new List<decimal?> { 1m, 2m, 3m };

        var overlay = OverlayBuilder.Build("X", times, values);

        Assert.Equal(2, overlay.Points.Count);
    }
}
