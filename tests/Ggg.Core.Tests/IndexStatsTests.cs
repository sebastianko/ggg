using Ggg.Core;

namespace Ggg.Core.Tests;

public class IndexStatsTests
{
    private static DateTime T(int hour) => new(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc).AddHours(hour);

    [Fact]
    public void ChangePercent_ComputesFirstToLast()
    {
        var points = new[] { new PointDto(T(0), 100m), new PointDto(T(12), 105m), new PointDto(T(24), 110m) };

        Assert.Equal(10m, IndexStats.ChangePercent(points, TimeSpan.FromHours(1)));
    }

    [Fact]
    public void ChangePercent_ReturnsNullWhenSpanTooShort()
    {
        var points = new[] { new PointDto(T(0), 100m), new PointDto(T(0).AddMinutes(30), 101m) };

        Assert.Null(IndexStats.ChangePercent(points, TimeSpan.FromHours(1)));
    }

    [Fact]
    public void ChangePercent_ReturnsNullForSinglePointOrNonPositiveBase()
    {
        Assert.Null(IndexStats.ChangePercent(new[] { new PointDto(T(0), 100m) }, TimeSpan.FromHours(1)));
        Assert.Null(IndexStats.ChangePercent(
            new[] { new PointDto(T(0), 0m), new PointDto(T(5), 10m) }, TimeSpan.FromHours(1)));
    }

    [Fact]
    public void LogReturnStdDev_ConstantSeriesIsZero()
    {
        var v = IndexStats.LogReturnStdDev(new[] { 100m, 100m, 100m, 100m });

        Assert.NotNull(v);
        Assert.True(Math.Abs(v!.Value) < 1e-12);
    }

    [Fact]
    public void LogReturnStdDev_MatchesManualCalculation()
    {
        var v = IndexStats.LogReturnStdDev(new[] { 100m, 110m, 100m });

        var expected = Math.Sqrt(2) * Math.Log(1.1);
        Assert.NotNull(v);
        Assert.True(Math.Abs(v!.Value - expected) < 1e-9);
    }

    [Fact]
    public void LogReturnStdDev_NeedsAtLeastTwoReturns()
    {
        Assert.Null(IndexStats.LogReturnStdDev(new[] { 100m, 110m }));
        Assert.Null(IndexStats.LogReturnStdDev(Array.Empty<decimal>()));
    }
}
