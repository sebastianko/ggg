using Ggg.Core;
using Ggg.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGggData(builder.Configuration);
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<MarketDbContext>().Database.EnsureCreated();
}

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

app.Run();
