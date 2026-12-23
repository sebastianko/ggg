using Ggg.Core;
using Ggg.Data;
using Microsoft.EntityFrameworkCore;

namespace Ggg.Collector;

public class Worker(
    IServiceScopeFactory scopes,
    IEnumerable<IPriceSource> sources,
    IEnumerable<ILeagueDiscovery> discovery,
    OhlcService ohlc,
    IndexService indexes,
    IndexOhlcService indexOhlc,
    IConfiguration config,
    ILogger<Worker> log) : BackgroundService
{
    public const int MinIntervalMinutes = 15;
    public const int DefaultIntervalMinutes = 60;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var configuredLeague = config["Collector:League"] ?? "auto";
        var minutes = ResolveInterval();

        using (var scope = scopes.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MarketDbContext>();
            await db.Database.EnsureCreatedAsync(ct);
            await SchemaUpgrades.EnsureAsync(db, ct);
            await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", ct);
        }

        log.LogInformation("Refresh interval: {Minutes} min (minimum {Min} min)", minutes, MinIntervalMinutes);

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(minutes));
        do
        {
            try { await RunOnce(configuredLeague, ct); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Collector cycle failed");
            }
        } while (await timer.WaitForNextTickAsync(ct));
    }

    private int ResolveInterval()
    {
        if (!int.TryParse(config["Collector:IntervalMinutes"], out var requested) || requested <= 0)
            return DefaultIntervalMinutes;

        if (requested < MinIntervalMinutes)
        {
            log.LogWarning(
                "Collector:IntervalMinutes = {Requested} is below the minimum; using {Min} min",
                requested, MinIntervalMinutes);
            return MinIntervalMinutes;
        }

        return requested;
    }

    private async Task<string?> ResolveLeague(string configured, CancellationToken ct)
    {
        if (!configured.Equals("auto", StringComparison.OrdinalIgnoreCase)) return configured;
        foreach (var d in discovery)
        {
            var name = await d.GetCurrentLeagueAsync(ct);
            if (!string.IsNullOrWhiteSpace(name)) return name;
        }
        return null;
    }

    private async Task RunOnce(string configuredLeague, CancellationToken ct)
    {
        var leagueName = await ResolveLeague(configuredLeague, ct);
        if (leagueName is null)
        {
            log.LogWarning("Could not resolve league (Collector:League = {Configured})", configuredLeague);
            return;
        }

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
                    item = new Item { Key = q.ItemKey, Name = q.Name, Category = q.Category, IconUrl = q.IconUrl };
                    items[q.ItemKey] = item;
                    db.Items.Add(item);
                }
                else if (item.IconUrl is null && q.IconUrl is not null)
                {
                    item.IconUrl = q.IconUrl;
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

        var now = DateTime.UtcNow;
        await ohlc.UpdateAsync(db, now, ct);
        await indexes.UpdateAsync(db, now, ct);
        await indexOhlc.UpdateAsync(db, now, ct);
    }
}
