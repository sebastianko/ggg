using Ggg.Core;
using Ggg.Data;
using Microsoft.EntityFrameworkCore;

namespace Ggg.Collector;

public class Worker(
    IServiceScopeFactory scopes,
    IEnumerable<IPriceSource> sources,
    IConfiguration config,
    ILogger<Worker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var leagueName = config["Collector:League"] ?? "Standard";
        var minutes = int.TryParse(config["Collector:IntervalMinutes"], out var m) && m > 0 ? m : 60;

        using (var scope = scopes.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketDbContext>();
            await db.Database.EnsureCreatedAsync(ct);
            await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", ct);
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(minutes));
        do
        {
            try { await RunOnce(leagueName, ct); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Collector cycle failed");
            }
        } while (await timer.WaitForNextTickAsync(ct));
    }

    private async Task RunOnce(string leagueName, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MarketDbContext>();

        var league = await db.Leagues.FirstOrDefaultAsync(l => l.Name == leagueName, ct);
        if (league is null)
        {
            league = new League { Name = leagueName };
            db.Leagues.Add(league);
        }

        var items = await db.Items.ToDictionaryAsync(i => i.Key, ct);
        var count = 0;
        foreach (var source in sources)
        {
            var quotes = await source.GetQuotesAsync(leagueName, ct);
            foreach (var q in quotes)
            {
                if (!items.TryGetValue(q.ItemKey, out var item))
                {
                    item = new Item { Key = q.ItemKey, Name = q.Name, Category = q.Category };
                    items[q.ItemKey] = item;
                    db.Items.Add(item);
                }
                db.Snapshots.Add(new PriceSnapshot
                {
                    Item = item,
                    League = league,
                    TimestampUtc = q.TimestampUtc,
                    PriceDivine = q.PriceDivine,
                    Volume = q.Volume,
                    Source = source.Name
                });
                count++;
            }
        }
        await db.SaveChangesAsync(ct);
        log.LogInformation("Saved {Count} snapshots for {League}", count, leagueName);
    }
}
