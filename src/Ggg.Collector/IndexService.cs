using System.Globalization;
using Ggg.Core;
using Ggg.Data;
using Microsoft.EntityFrameworkCore;

namespace Ggg.Collector;

public class IndexService(IConfiguration config, ILogger<IndexService> log)
{
    private sealed record Options(
        int WindowDays,
        decimal MaxWeight,
        decimal MinAvgVolume,
        int MinPoints,
        TimeSpan MaxStale,
        HashSet<string> Exclude);

    private static readonly IReadOnlyDictionary<int, decimal> NoWeights = new Dictionary<int, decimal>();

    private Options ReadOptions()
    {
        static bool Dec(string? s, out decimal v) =>
            decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out v);

        var exclude = (config["Index:ExcludeKeys"] ?? "divine")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return new Options(
            int.TryParse(config["Index:WindowDays"], out var wd) && wd >= 1 ? wd : 7,
            Dec(config["Index:MaxWeight"], out var mw) && mw > 0 && mw <= 1 ? mw : 0.25m,
            Dec(config["Index:MinAvgVolume"], out var mv) && mv >= 0 ? mv : 10m,
            int.TryParse(config["Index:MinPoints"], out var mp) && mp >= 1 ? mp : 24,
            TimeSpan.FromHours(int.TryParse(config["Index:MaxStaleHours"], out var ms) && ms >= 1 ? ms : 24),
            new HashSet<string>(exclude, StringComparer.OrdinalIgnoreCase));
    }

    public async Task UpdateAsync(MarketDbContext db, DateTime nowUtc, CancellationToken ct)
    {
        var options = ReadOptions();
        var leagueIds = await db.Leagues.AsNoTracking().Select(l => l.Id).ToListAsync(ct);
        foreach (var leagueId in leagueIds)
            await UpdateLeagueAsync(db, leagueId, nowUtc, options, ct);
    }

    private async Task UpdateLeagueAsync(
        MarketDbContext db, int leagueId, DateTime nowUtc, Options o, CancellationToken ct)
    {
        var items = await db.Items.AsNoTracking().ToDictionaryAsync(i => i.Id, ct);
        var today = CandleBuilder.PeriodStart(nowUtc, OhlcInterval.Daily);

        await EnsureWeightsAsync(db, leagueId, today, items, o, ct);

        var weightRows = await db.IndexWeights.AsNoTracking()
            .Where(w => w.LeagueId == leagueId)
            .ToListAsync(ct);
        if (weightRows.Count == 0)
        {
            log.LogInformation("Indices: no eligible constituents yet for league {LeagueId}", leagueId);
            return;
        }

        var weightSets = weightRows
            .GroupBy(w => w.IndexKey)
            .ToDictionary(
                g => g.Key,
                g => g.GroupBy(w => w.EffectiveDateUtc.Date)
                    .OrderBy(d => d.Key)
                    .Select(d => (Date: d.Key, Weights: (IReadOnlyDictionary<int, decimal>)d.ToDictionary(w => w.ItemId, w => w.Weight)))
                    .ToList());

        var last = new Dictionary<string, IndexValue>();
        foreach (var key in weightSets.Keys)
        {
            var v = await db.IndexValues.AsNoTracking()
                .Where(x => x.LeagueId == leagueId && x.IndexKey == key)
                .OrderByDescending(x => x.TimestampUtc)
                .FirstOrDefaultAsync(ct);
            if (v is not null) last[key] = v;
        }

        var from = weightSets
            .Select(kv => last.TryGetValue(kv.Key, out var l) ? l.TimestampUtc : kv.Value[0].Date)
            .Min();

        var snaps = await db.Snapshots.AsNoTracking()
            .Where(s => s.LeagueId == leagueId && s.TimestampUtc >= from - o.MaxStale)
            .Select(s => new { s.ItemId, s.TimestampUtc, s.PriceDivine, s.Volume })
            .ToListAsync(ct);
        if (snaps.Count == 0) return;

        var prices = snaps
            .GroupBy(s => s.ItemId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<PricePoint>)g
                    .OrderBy(s => s.TimestampUtc)
                    .Select(s => new PricePoint(s.TimestampUtc, s.PriceDivine, s.Volume))
                    .ToList());

        var times = snaps.Select(s => s.TimestampUtc).Distinct().Where(t => t >= from).OrderBy(t => t).ToList();

        var added = 0;
        foreach (var (key, sets) in weightSets)
        {
            List<DateTime> keyTimes;
            decimal? start = null;
            if (last.TryGetValue(key, out var lastValue))
            {
                keyTimes = new List<DateTime> { lastValue.TimestampUtc };
                keyTimes.AddRange(times.Where(t => t > lastValue.TimestampUtc));
                start = lastValue.Value;
            }
            else
            {
                var firstDate = sets[0].Date;
                keyTimes = times.Where(t => t >= firstDate).ToList();
            }

            if (keyTimes.Count <= (start.HasValue ? 1 : 0)) continue;

            IReadOnlyDictionary<int, decimal> WeightsAt(DateTime t)
            {
                IReadOnlyDictionary<int, decimal>? found = null;
                foreach (var s in sets)
                {
                    if (s.Date <= t.Date) found = s.Weights;
                    else break;
                }
                return found ?? NoWeights;
            }

            var series = IndexCalculator.BuildSeries(keyTimes, prices, WeightsAt, start, o.MaxStale);
            foreach (var p in series)
            {
                db.IndexValues.Add(new IndexValue
                {
                    LeagueId = leagueId,
                    IndexKey = key,
                    TimestampUtc = p.TimeUtc,
                    Value = p.Value,
                    ConstituentCount = p.ConstituentCount
                });
            }
            added += series.Count;
        }

        await db.SaveChangesAsync(ct);
        log.LogInformation("Indices updated for league {LeagueId}: {Added} new values across {Count} indices",
            leagueId, added, weightSets.Count);
    }

    // Weights are recalculated once per UTC day from the average turnover over the window.
    private static async Task EnsureWeightsAsync(
        MarketDbContext db, int leagueId, DateTime today, Dictionary<int, Item> items, Options o, CancellationToken ct)
    {
        if (await db.IndexWeights.AnyAsync(w => w.LeagueId == leagueId && w.EffectiveDateUtc >= today, ct))
            return;

        var windowStart = today.AddDays(-o.WindowDays);
        var rows = await db.Snapshots.AsNoTracking()
            .Where(s => s.LeagueId == leagueId && s.TimestampUtc >= windowStart)
            .Select(s => new { s.ItemId, s.Volume })
            .ToListAsync(ct);

        var eligible = rows
            .GroupBy(r => r.ItemId)
            .Select(g => (ItemId: g.Key, Count: g.Count(), Avg: g.Average(r => r.Volume)))
            .Where(x => x.Count >= o.MinPoints
                        && x.Avg >= o.MinAvgVolume
                        && items.TryGetValue(x.ItemId, out var item)
                        && !o.Exclude.Contains(item.Key))
            .ToList();

        if (eligible.Count == 0) return;

        AddWeights(db, leagueId, today, "market", eligible.ToDictionary(x => x.ItemId, x => x.Avg), o);
        foreach (var g in eligible.GroupBy(x => items[x.ItemId].Category))
            AddWeights(db, leagueId, today, $"cat:{g.Key}", g.ToDictionary(x => x.ItemId, x => x.Avg), o);

        await db.SaveChangesAsync(ct);
    }

    private static void AddWeights(
        MarketDbContext db, int leagueId, DateTime date, string indexKey, Dictionary<int, decimal> raw, Options o)
    {
        var capped = IndexCalculator.CapWeights(raw, o.MaxWeight);
        foreach (var (itemId, weight) in capped)
        {
            db.IndexWeights.Add(new IndexWeight
            {
                LeagueId = leagueId,
                IndexKey = indexKey,
                EffectiveDateUtc = date,
                ItemId = itemId,
                Weight = weight
            });
        }
    }
}
