using Ggg.Core;
using Ggg.Data;
using Microsoft.EntityFrameworkCore;

namespace Ggg.Collector;

public class OhlcService(IConfiguration config, ILogger<OhlcService> log)
{
    private record Key(int LeagueId, int ItemId, long PeriodTicks);

    public async Task UpdateAsync(MarketDbContext db, DateTime nowUtc, CancellationToken ct)
    {
        var lookback = int.TryParse(config["Ohlc:DailyLookbackDays"], out var d) && d >= 1 ? d : 2;
        var today = CandleBuilder.PeriodStart(nowUtc, OhlcInterval.Daily);
        var fromDay = today.AddDays(-lookback);

        // First run on an existing database: backfill from the oldest snapshot.
        if (!await db.Ohlc.AnyAsync(o => o.Interval == OhlcInterval.Daily, ct))
        {
            var first = await db.Snapshots.AsNoTracking()
                .OrderBy(s => s.TimestampUtc)
                .Select(s => (DateTime?)s.TimestampUtc)
                .FirstOrDefaultAsync(ct);
            if (first is { } f) fromDay = CandleBuilder.PeriodStart(f, OhlcInterval.Daily);
        }

        var daily = await UpsertDailyAsync(db, fromDay, ct);
        var weekFrom = CandleBuilder.PeriodStart(fromDay, OhlcInterval.Weekly);
        var weekly = await UpsertWeeklyAsync(db, weekFrom, ct);

        log.LogInformation("OHLC updated: {Daily} daily and {Weekly} weekly candles from {From:yyyy-MM-dd}",
            daily, weekly, fromDay);
    }

    private static async Task<int> UpsertDailyAsync(MarketDbContext db, DateTime fromDay, CancellationToken ct)
    {
        var rows = await db.Snapshots.AsNoTracking()
            .Where(s => s.TimestampUtc >= fromDay)
            .Select(s => new { s.LeagueId, s.ItemId, s.TimestampUtc, s.PriceDivine, s.Volume })
            .ToListAsync(ct);

        var existing = await LoadExistingAsync(db, OhlcInterval.Daily, fromDay, ct);

        var count = 0;
        foreach (var g in rows.GroupBy(r => (r.LeagueId, r.ItemId)))
        {
            var candles = CandleBuilder.BuildDaily(
                g.Select(r => new PricePoint(r.TimestampUtc, r.PriceDivine, r.Volume)));
            foreach (var c in candles)
            {
                Apply(db, existing, g.Key.LeagueId, g.Key.ItemId, OhlcInterval.Daily, c);
                count++;
            }
        }

        await db.SaveChangesAsync(ct);
        return count;
    }

    private static async Task<int> UpsertWeeklyAsync(MarketDbContext db, DateTime weekFrom, CancellationToken ct)
    {
        var dailyRows = await db.Ohlc.AsNoTracking()
            .Where(o => o.Interval == OhlcInterval.Daily && o.PeriodStartUtc >= weekFrom)
            .ToListAsync(ct);

        var existing = await LoadExistingAsync(db, OhlcInterval.Weekly, weekFrom, ct);

        var count = 0;
        foreach (var g in dailyRows.GroupBy(o => (o.LeagueId, o.ItemId)))
        {
            var candles = CandleBuilder.BuildWeekly(g.Select(o => new Candle(
                o.PeriodStartUtc, o.Open, o.High, o.Low, o.Close, o.VolumeAvg, o.VolumeClose, o.PointCount)));
            foreach (var c in candles)
            {
                Apply(db, existing, g.Key.LeagueId, g.Key.ItemId, OhlcInterval.Weekly, c);
                count++;
            }
        }

        await db.SaveChangesAsync(ct);
        return count;
    }

    private static async Task<Dictionary<Key, OhlcAggregate>> LoadExistingAsync(
        MarketDbContext db, OhlcInterval interval, DateTime from, CancellationToken ct)
    {
        var list = await db.Ohlc
            .Where(o => o.Interval == interval && o.PeriodStartUtc >= from)
            .ToListAsync(ct);
        return list.ToDictionary(o => new Key(o.LeagueId, o.ItemId, o.PeriodStartUtc.Ticks));
    }

    private static void Apply(
        MarketDbContext db,
        Dictionary<Key, OhlcAggregate> existing,
        int leagueId, int itemId, OhlcInterval interval, Candle c)
    {
        var key = new Key(leagueId, itemId, c.PeriodStartUtc.Ticks);
        if (!existing.TryGetValue(key, out var row))
        {
            row = new OhlcAggregate
            {
                LeagueId = leagueId,
                ItemId = itemId,
                Interval = interval,
                PeriodStartUtc = c.PeriodStartUtc
            };
            db.Ohlc.Add(row);
            existing[key] = row;
        }

        row.Open = c.Open;
        row.High = c.High;
        row.Low = c.Low;
        row.Close = c.Close;
        row.VolumeAvg = c.VolumeAvg;
        row.VolumeClose = c.VolumeClose;
        row.PointCount = c.PointCount;
    }
}
