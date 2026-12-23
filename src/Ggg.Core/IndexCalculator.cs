namespace Ggg.Core;

public record IndexPoint(DateTime TimeUtc, decimal Value, int ConstituentCount);

public static class IndexCalculator
{
    // Normalizes raw weights to sum 1 and caps each at maxWeight, redistributing the excess
    // proportionally to the uncapped items. If the cap is infeasible (n * cap < 1), the cap becomes 1/n.
    public static Dictionary<TKey, decimal> CapWeights<TKey>(IReadOnlyDictionary<TKey, decimal> raw, decimal maxWeight)
        where TKey : notnull
    {
        var n = raw.Count;
        if (n == 0) return new Dictionary<TKey, decimal>();

        var cap = Math.Max(maxWeight, 1m / n);
        var total = raw.Values.Sum();
        if (total <= 0) return raw.ToDictionary(kv => kv.Key, _ => 1m / n);

        var w = raw.ToDictionary(kv => kv.Key, kv => kv.Value / total);
        var capped = new HashSet<TKey>();

        for (var iter = 0; iter <= n; iter++)
        {
            var over = w.Where(kv => !capped.Contains(kv.Key) && kv.Value > cap).Select(kv => kv.Key).ToList();
            if (over.Count == 0) break;

            foreach (var k in over)
            {
                w[k] = cap;
                capped.Add(k);
            }

            var free = w.Keys.Where(k => !capped.Contains(k)).ToList();
            if (free.Count == 0) break;

            var remaining = 1m - capped.Count * cap;
            var freeRaw = free.Sum(k => raw[k]);
            foreach (var k in free)
                w[k] = freeRaw > 0 ? raw[k] / freeRaw * remaining : remaining / free.Count;
        }

        return w;
    }

    // Last known price at or before t, or null if none exists or it is older than maxStale.
    public static decimal? PriceAt(IReadOnlyList<PricePoint> sorted, DateTime t, TimeSpan maxStale)
    {
        int lo = 0, hi = sorted.Count - 1, idx = -1;
        while (lo <= hi)
        {
            var mid = (lo + hi) / 2;
            if (sorted[mid].TimeUtc <= t) { idx = mid; lo = mid + 1; }
            else hi = mid - 1;
        }

        if (idx < 0) return null;
        var p = sorted[idx];
        return t - p.TimeUtc > maxStale ? null : p.Price;
    }

    // Chain-linked index: I(t) = I(t-1) * sum(w_i * P_i(t) / P_i(t-1)) / sum(w_i),
    // summed over items priced at both t and t-1 (weights are renormalized implicitly).
    // If startValue is given, times[0] is the anchor (its value is startValue) and is not emitted.
    // Otherwise the series starts at baseValue at the first time with any priced constituent.
    public static List<IndexPoint> BuildSeries<TKey>(
        IReadOnlyList<DateTime> times,
        IReadOnlyDictionary<TKey, IReadOnlyList<PricePoint>> prices,
        Func<DateTime, IReadOnlyDictionary<TKey, decimal>> weightsAt,
        decimal? startValue,
        TimeSpan maxStale,
        decimal baseValue = 100m)
        where TKey : notnull
    {
        var result = new List<IndexPoint>();
        if (times.Count == 0) return result;

        decimal? current = startValue;
        var prevTime = times[0];
        var first = startValue.HasValue ? 1 : 0;

        for (var i = first; i < times.Count; i++)
        {
            var t = times[i];
            var weights = weightsAt(t);

            if (current is null)
            {
                var priced = weights.Count(kv => Lookup(prices, kv.Key, t, maxStale) is not null);
                if (priced == 0) continue;
                current = baseValue;
                result.Add(new IndexPoint(t, baseValue, priced));
                prevTime = t;
                continue;
            }

            decimal num = 0, den = 0;
            var n = 0;
            foreach (var (key, w) in weights)
            {
                if (w <= 0) continue;
                var cur = Lookup(prices, key, t, maxStale);
                var prev = Lookup(prices, key, prevTime, maxStale);
                if (cur is null || prev is null || prev.Value <= 0) continue;
                num += w * (cur.Value / prev.Value);
                den += w;
                n++;
            }

            if (n > 0 && den > 0) current = current.Value * (num / den);
            result.Add(new IndexPoint(t, current.Value, n));
            prevTime = t;
        }

        return result;
    }

    private static decimal? Lookup<TKey>(
        IReadOnlyDictionary<TKey, IReadOnlyList<PricePoint>> prices, TKey key, DateTime t, TimeSpan maxStale)
        where TKey : notnull =>
        prices.TryGetValue(key, out var list) ? PriceAt(list, t, maxStale) : null;
}
