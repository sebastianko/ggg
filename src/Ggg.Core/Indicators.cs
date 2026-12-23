namespace Ggg.Core;

public static class Indicators
{
    public static List<decimal?> Sma(IReadOnlyList<decimal> values, int period)
    {
        var result = new List<decimal?>(values.Count);
        decimal sum = 0;
        for (var i = 0; i < values.Count; i++)
        {
            sum += values[i];
            if (i >= period) sum -= values[i - period];
            result.Add(i >= period - 1 ? sum / period : null);
        }
        return result;
    }

    public static List<decimal?> Ema(IReadOnlyList<decimal> values, int period)
    {
        var result = new List<decimal?>(values.Count);
        var k = 2m / (period + 1);
        decimal? prev = null;
        for (var i = 0; i < values.Count; i++)
        {
            prev = prev is null ? values[i] : values[i] * k + prev * (1 - k);
            result.Add(i >= period - 1 ? prev : null);
        }
        return result;
    }
}
