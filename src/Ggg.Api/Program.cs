using Ggg.Core;
using Ggg.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGggData(builder.Configuration);
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var startupDb = scope.ServiceProvider.GetRequiredService<MarketDbContext>();
    startupDb.Database.EnsureCreated();
    await SchemaUpgrades.EnsureAsync(startupDb, CancellationToken.None);
}

static string IndexDisplayName(string key) =>
    key == "market" ? "Rynek" : key.StartsWith("cat:", StringComparison.Ordinal) ? key[4..] : key;

app.MapGet("/api/leagues", async (MarketDbContext db) =>
    await db.Leagues.AsNoTracking().Select(l => l.Name).ToListAsync());

app.MapGet("/api/categories", async (MarketDbContext db) =>
    await db.Items.AsNoTracking().Select(i => i.Category).Distinct().OrderBy(c => c).ToListAsync());

app.MapGet("/api/quotes", async (MarketDbContext db, string? league, string? category, decimal? minVolume) =>
{
    var lg = league ?? await db.Leagues.Select(l => l.Name).FirstOrDefaultAsync();
    if (lg is null) return Results.Ok(Array.Empty<QuoteDto>());

    var threshold = minVolume ?? 10m;
    var since = DateTime.UtcNow.AddHours(-25);
    var rows = await db.Snapshots.AsNoTracking()
        .Where(s => s.League.Name == lg && s.TimestampUtc >= since
                    && (category == null || s.Item.Category == category))
        .Select(s => new
        {
            s.ItemId, s.Item.Key, s.Item.Name, s.Item.Category,
            s.TimestampUtc, s.PriceDivine, s.Volume
        })
        .ToListAsync();

    var quotes = rows.GroupBy(r => r.ItemId).Select(g =>
    {
        var ordered = g.OrderBy(r => r.TimestampUtc).ToList();
        var first = ordered[0];
        var last = ordered[^1];
        var low = last.Volume < threshold;
        decimal? change = !low && last.TimestampUtc - first.TimestampUtc >= TimeSpan.FromHours(1) && first.PriceDivine > 0
            ? Math.Round((last.PriceDivine - first.PriceDivine) / first.PriceDivine * 100, 2)
            : null;
        return new QuoteDto(last.Key, last.Name, last.Category, last.PriceDivine, last.Volume, change, low, last.TimestampUtc);
    }).OrderByDescending(q => q.Volume).ToList();

    return Results.Ok(quotes);
});

app.MapGet("/api/history/{key}", async (MarketDbContext db, string key, string? league, int? days) =>
{
    var lg = league ?? await db.Leagues.Select(l => l.Name).FirstOrDefaultAsync();
    if (lg is null) return Results.Ok(Array.Empty<HistoryPointDto>());

    var since = DateTime.UtcNow.AddDays(-(days ?? 30));
    var rows = await db.Snapshots.AsNoTracking()
        .Where(s => s.League.Name == lg && s.Item.Key == key && s.TimestampUtc >= since)
        .Select(s => new { s.TimestampUtc, s.PriceDivine, s.Volume })
        .ToListAsync();

    return Results.Ok(rows.OrderBy(r => r.TimestampUtc)
        .Select(r => new HistoryPointDto(r.TimestampUtc, r.PriceDivine, r.Volume)).ToList());
});

app.MapGet("/api/ohlc/{key}", async (MarketDbContext db, string key, string? league, string? interval, int? days) =>
{
    var lg = league ?? await db.Leagues.Select(l => l.Name).FirstOrDefaultAsync();
    if (lg is null) return Results.Ok(Array.Empty<OhlcPointDto>());

    var leagueId = await db.Leagues.Where(l => l.Name == lg).Select(l => (int?)l.Id).FirstOrDefaultAsync();
    var itemId = await db.Items.Where(i => i.Key == key).Select(i => (int?)i.Id).FirstOrDefaultAsync();
    if (leagueId is null || itemId is null) return Results.Ok(Array.Empty<OhlcPointDto>());

    var iv = string.Equals(interval, "weekly", StringComparison.OrdinalIgnoreCase)
        ? OhlcInterval.Weekly
        : OhlcInterval.Daily;
    var since = DateTime.UtcNow.AddDays(-(days ?? (iv == OhlcInterval.Weekly ? 365 : 90)));

    var rows = await db.Ohlc.AsNoTracking()
        .Where(o => o.LeagueId == leagueId && o.ItemId == itemId && o.Interval == iv && o.PeriodStartUtc >= since)
        .ToListAsync();

    return Results.Ok(rows.OrderBy(o => o.PeriodStartUtc)
        .Select(o => new OhlcPointDto(o.PeriodStartUtc, o.Open, o.High, o.Low, o.Close, o.VolumeAvg)).ToList());
});

app.MapGet("/api/indices", async (MarketDbContext db, string? league) =>
{
    var lg = league ?? await db.Leagues.Select(l => l.Name).FirstOrDefaultAsync();
    if (lg is null) return Results.Ok(Array.Empty<IndexSummaryDto>());

    var leagueId = await db.Leagues.Where(l => l.Name == lg).Select(l => (int?)l.Id).FirstOrDefaultAsync();
    if (leagueId is null) return Results.Ok(Array.Empty<IndexSummaryDto>());

    var maxTs = await db.IndexValues.AsNoTracking()
        .Where(v => v.LeagueId == leagueId)
        .OrderByDescending(v => v.TimestampUtc)
        .Select(v => (DateTime?)v.TimestampUtc)
        .FirstOrDefaultAsync();
    if (maxTs is null) return Results.Ok(Array.Empty<IndexSummaryDto>());

    var since = maxTs.Value.AddHours(-25);
    var rows = await db.IndexValues.AsNoTracking()
        .Where(v => v.LeagueId == leagueId && v.TimestampUtc >= since)
        .Select(v => new { v.IndexKey, v.TimestampUtc, v.Value, v.ConstituentCount })
        .ToListAsync();

    var summaries = rows.GroupBy(r => r.IndexKey).Select(g =>
    {
        var ordered = g.OrderBy(r => r.TimestampUtc).ToList();
        var points = ordered.Select(r => new PointDto(r.TimestampUtc, r.Value)).ToList();
        var vol = IndexStats.LogReturnStdDev(ordered.Select(r => r.Value).ToList());
        var last = ordered[^1];
        return new IndexSummaryDto(
            g.Key,
            IndexDisplayName(g.Key),
            last.Value,
            IndexStats.ChangePercent(points, TimeSpan.FromHours(1)),
            vol is null ? null : Math.Round((decimal)vol.Value * 100, 4),
            last.ConstituentCount,
            last.TimestampUtc);
    })
    .OrderBy(s => s.Key == "market" ? 0 : 1)
    .ThenBy(s => s.Name)
    .ToList();

    return Results.Ok(summaries);
});

app.MapGet("/api/indices/history", async (MarketDbContext db, string key, string? league, int? days) =>
{
    var lg = league ?? await db.Leagues.Select(l => l.Name).FirstOrDefaultAsync();
    if (lg is null) return Results.Ok(Array.Empty<PointDto>());

    var leagueId = await db.Leagues.Where(l => l.Name == lg).Select(l => (int?)l.Id).FirstOrDefaultAsync();
    if (leagueId is null) return Results.Ok(Array.Empty<PointDto>());

    var since = DateTime.UtcNow.AddDays(-(days ?? 30));
    var rows = await db.IndexValues.AsNoTracking()
        .Where(v => v.LeagueId == leagueId && v.IndexKey == key && v.TimestampUtc >= since)
        .Select(v => new { v.TimestampUtc, v.Value })
        .ToListAsync();

    return Results.Ok(rows.OrderBy(r => r.TimestampUtc)
        .Select(r => new PointDto(r.TimestampUtc, r.Value)).ToList());
});

app.MapGet("/api/indices/ohlc", async (MarketDbContext db, string key, string? league, string? interval, int? days) =>
{
    var lg = league ?? await db.Leagues.Select(l => l.Name).FirstOrDefaultAsync();
    if (lg is null) return Results.Ok(Array.Empty<OhlcPointDto>());

    var leagueId = await db.Leagues.Where(l => l.Name == lg).Select(l => (int?)l.Id).FirstOrDefaultAsync();
    if (leagueId is null) return Results.Ok(Array.Empty<OhlcPointDto>());

    var iv = string.Equals(interval, "weekly", StringComparison.OrdinalIgnoreCase)
        ? OhlcInterval.Weekly
        : OhlcInterval.Daily;
    var since = DateTime.UtcNow.AddDays(-(days ?? (iv == OhlcInterval.Weekly ? 365 : 90)));

    var rows = await db.IndexOhlc.AsNoTracking()
        .Where(c => c.LeagueId == leagueId && c.IndexKey == key && c.Interval == iv && c.PeriodStartUtc >= since)
        .ToListAsync();

    return Results.Ok(rows.OrderBy(c => c.PeriodStartUtc)
        .Select(c => new OhlcPointDto(c.PeriodStartUtc, c.Open, c.High, c.Low, c.Close, 0m)).ToList());
});

app.Run();
