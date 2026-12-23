using Ggg.Core;

namespace Ggg.Core.Tests;

public class IndexCalculatorTests
{
    private static DateTime T(int hour) => new(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc).AddHours(hour);

    private static void Close(decimal expected, decimal actual) =>
        Assert.True(Math.Abs(expected - actual) < 0.0000001m, $"expected {expected}, actual {actual}");

    private static IReadOnlyList<PricePoint> Series(params (int Hour, decimal Price)[] points) =>
        points.Select(p => new PricePoint(T(p.Hour), p.Price, 100m)).ToList();

    private static Func<DateTime, IReadOnlyDictionary<string, decimal>> Fixed(params (string Key, decimal Weight)[] w)
    {
        IReadOnlyDictionary<string, decimal> d = w.ToDictionary(x => x.Key, x => x.Weight);
        return _ => d;
    }

    [Fact]
    public void CapWeights_EqualInput_StaysEqual()
    {
        var raw = new Dictionary<string, decimal> { ["a"] = 1, ["b"] = 1, ["c"] = 1, ["d"] = 1 };

        var w = IndexCalculator.CapWeights(raw, 0.25m);

        Assert.All(w.Values, v => Close(0.25m, v));
    }

    [Fact]
    public void CapWeights_CapsDominantItemAndRedistributes()
    {
        var raw = new Dictionary<string, decimal> { ["a"] = 70, ["b"] = 10, ["c"] = 10, ["d"] = 10 };

        var w = IndexCalculator.CapWeights(raw, 0.4m);

        Close(0.4m, w["a"]);
        Close(0.2m, w["b"]);
        Close(0.2m, w["c"]);
        Close(0.2m, w["d"]);
    }

    [Fact]
    public void CapWeights_TooFewItems_FallsBackToOneOverN()
    {
        var raw = new Dictionary<string, decimal> { ["a"] = 9, ["b"] = 1 };

        var w = IndexCalculator.CapWeights(raw, 0.25m);

        Close(0.5m, w["a"]);
        Close(0.5m, w["b"]);
    }

    [Fact]
    public void CapWeights_SumsToOneAndRespectsCap()
    {
        var raw = new Dictionary<string, decimal>
        {
            ["a"] = 100, ["b"] = 50, ["c"] = 25, ["d"] = 10, ["e"] = 5, ["f"] = 1
        };

        var w = IndexCalculator.CapWeights(raw, 0.25m);

        Close(1m, w.Values.Sum());
        Assert.All(w.Values, v => Assert.True(v <= 0.25m + 0.0000001m));
    }

    [Fact]
    public void PriceAt_CarriesForwardOnlyWithinStaleLimit()
    {
        var s = Series((0, 10m));
        var stale = TimeSpan.FromHours(24);

        Assert.Equal(10m, IndexCalculator.PriceAt(s, T(2), stale));
        Assert.Equal(10m, IndexCalculator.PriceAt(s, T(24), stale));
        Assert.Null(IndexCalculator.PriceAt(s, T(30), stale));
        Assert.Null(IndexCalculator.PriceAt(s, T(-1), stale));
    }

    [Fact]
    public void BuildSeries_StartsAtBaseAndChainsPriceRelatives()
    {
        var prices = new Dictionary<string, IReadOnlyList<PricePoint>>
        {
            ["a"] = Series((0, 100m), (1, 110m), (2, 110m)),
            ["b"] = Series((0, 50m), (1, 50m), (2, 45m))
        };

        var s = IndexCalculator.BuildSeries(
            new[] { T(0), T(1), T(2) }, prices, Fixed(("a", 0.5m), ("b", 0.5m)), null, TimeSpan.FromHours(24));

        Assert.Equal(3, s.Count);
        Assert.Equal(100m, s[0].Value);
        Assert.Equal(105m, s[1].Value);
        Assert.Equal(99.75m, s[2].Value);
    }

    [Fact]
    public void BuildSeries_ContinuesFromAnchorWithoutEmittingIt()
    {
        var prices = new Dictionary<string, IReadOnlyList<PricePoint>>
        {
            ["a"] = Series((0, 100m), (1, 110m)),
            ["b"] = Series((0, 50m), (1, 55m))
        };

        var s = IndexCalculator.BuildSeries(
            new[] { T(0), T(1) }, prices, Fixed(("a", 0.5m), ("b", 0.5m)), 200m, TimeSpan.FromHours(24));

        var p = Assert.Single(s);
        Assert.Equal(T(1), p.TimeUtc);
        Assert.Equal(220m, p.Value);
    }

    [Fact]
    public void BuildSeries_ItemWithStalePriceIsExcludedAndWeightsRenormalize()
    {
        var prices = new Dictionary<string, IReadOnlyList<PricePoint>>
        {
            ["a"] = Series((0, 100m), (1, 110m)),
            ["b"] = Series((0, 50m))
        };

        var s = IndexCalculator.BuildSeries(
            new[] { T(0), T(1) }, prices, Fixed(("a", 0.5m), ("b", 0.5m)), null, TimeSpan.FromMinutes(30));

        Assert.Equal(2, s.Count);
        Assert.Equal(110m, s[1].Value);
        Assert.Equal(1, s[1].ConstituentCount);
    }

    [Fact]
    public void BuildSeries_SkipsTimesWithoutAnyPricedConstituent()
    {
        var prices = new Dictionary<string, IReadOnlyList<PricePoint>>
        {
            ["a"] = Series((1, 10m), (2, 11m))
        };

        var s = IndexCalculator.BuildSeries(
            new[] { T(0), T(1), T(2) }, prices, Fixed(("a", 1m)), null, TimeSpan.FromHours(24));

        Assert.Equal(2, s.Count);
        Assert.Equal(T(1), s[0].TimeUtc);
        Assert.Equal(100m, s[0].Value);
        Assert.Equal(110m, s[1].Value);
    }
}
