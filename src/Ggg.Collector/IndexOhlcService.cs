using Ggg.Core;
using Ggg.Data;
using Microsoft.EntityFrameworkCore;

namespace Ggg.Collector;

// Daily candles are built from the stored index series, weekly candles from the daily ones.
// Indices have no volume, so the volume arguments passed to CandleBuilder are zero and ignored.
public class IndexOhlcService(IConfiguration config, ILogger<IndexOhlcService> log)
{
    private record Key(int LeagueId, string IndexKey, long PeriodTicks);

    public async Task UpdateAsync(MarketDbContext db, DateTime nowUtc, CancellationToken ct)
    {
        var lookback = int.TryParse(config["Index:OhlcLookbackDays"], out var d) && d >= 1 ? d : 2;
        var today = CandleBuilder.PeriodStart(nowUtc, OhlcInterval.Daily);
        var fromDay = today.AddDays(-lookback);

        // First run: backfill from the oldest stored index value.
        if (!await db.IndexOhlc.AnyAsync(c => c.Interval == OhlcInterval.Daily, ct))
        {
            var first = await db.IndexValues.AsNoTracking()
                .OrderBy(v => v.TimestampUtc)
                .Select(v => (DateTime?)v.TimestampUtc)
                .FirstOrDefaultAsync(ct);
            if (first is not { } f) return;
            fromDay = CandleBuilder.PeriodStart(f, OhlcInterval.Daily);
        }

        var daily = await UpsertDailyAsync(db, fromDay, ct);
        var weekFrom = CandleBuilder.PeriodStart(fromDay, OhlcInterval.Weekly);
        var weekly = await UpsertWeeklyAsync(db, weekFrom, ct);

        log.LogInformation("Index OHLC updated: {Daily} daily and {Weekly} weekly candles from {From:yyyy-MM-dd}",
            daily, weekly, fromDay);
    }

    private static async Task<int> UpsertDailyAsync(MarketDbContext db, DateTime fromDay, CancellationToken ct)
    {
        var rows = await db.IndexValues.AsNoTracking()
            .Where(v => v.TimestampUtc >= fromDay)
            .Select(v => new { v.LeagueId, v.IndexKey, v.TimestampUtc, v.Value })
            .ToListAsync(ct);

        var existing = await LoadExistingAsync(db, OhlcInterval.Daily, fromDay, ct);

        var count = 0;
        foreach (var g in rows.GroupBy(r => (r.LeagueId, r.IndexKey)))
        {
            var candles = CandleBuilder.BuildDaily(g.Select(r => new PricePoint(r.TimestampUtc, r.Value, 0m)));
            foreach (var c in candles)
            {
                Apply(db, existing, g.Key.LeagueId, g.Key.IndexKey, OhlcInterval.Daily, c);
                count++;
            }
        }

        await db.SaveChangesAsync(ct);
        return count;
    }

    private static async Task<int> UpsertWeeklyAsync(MarketDbContext db, DateTime weekFrom, CancellationToken ct)
    {
        var dailyRows = await db.IndexOhlc.AsNoTracking()
            .Where(c => c.Interval == OhlcInterval.Daily && c.PeriodStartUtc >= weekFrom)
            .ToListAsync(ct);

        var existing = await LoadExistingAsync(db, OhlcInterval.Weekly, weekFrom, ct);

        var count = 0;
        foreach (var g in dailyRows.GroupBy(c => (c.LeagueId, c.IndexKey)))
        {
            var candles = CandleBuilder.BuildWeekly(g.Select(c => new Candle(
                c.PeriodStartUtc, c.Open, c.High, c.Low, c.Close, 0m, 0m, c.PointCount)));
            foreach (var c in candles)
            {
                Apply(db, existing, g.Key.LeagueId, g.Key.IndexKey, OhlcInterval.Weekly, c);
                count++;
            }
        }

        await db.SaveChangesAsync(ct);
        return count;
    }

    private static async Task<Dictionary<Key, IndexCandle>> LoadExistingAsync(
        MarketDbContext db, OhlcInterval interval, DateTime from, CancellationToken ct)
    {
        var list = await db.IndexOhlc
            .Where(c => c.Interval == interval && c.PeriodStartUtc >= from)
            .ToListAsync(ct);
        return list.ToDictionary(c => new Key(c.LeagueId, c.IndexKey, c.PeriodStartUtc.Ticks));
    }

    private static void Apply(
        MarketDbContext db,
        Dictionary<Key, IndexCandle> existing,
        int leagueId, string indexKey, OhlcInterval interval, Candle c)
    {
        var key = new Key(leagueId, indexKey, c.PeriodStartUtc.Ticks);
        if (!existing.TryGetValue(key, out var row))
        {
            row = new IndexCandle
            {
                LeagueId = leagueId,
                IndexKey = indexKey,
                Interval = interval,
                PeriodStartUtc = c.PeriodStartUtc
            };
            db.IndexOhlc.Add(row);
            existing[key] = row;
        }

        row.Open = c.Open;
        row.High = c.High;
        row.Low = c.Low;
        row.Close = c.Close;
        row.PointCount = c.PointCount;
    }
}
