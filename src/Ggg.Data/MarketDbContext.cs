using Microsoft.EntityFrameworkCore;

namespace Ggg.Data;

public class MarketDbContext(DbContextOptions<MarketDbContext> options) : DbContext(options)
{
    public DbSet<League> Leagues => Set<League>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<PriceSnapshot> Snapshots => Set<PriceSnapshot>();
    public DbSet<OhlcAggregate> Ohlc => Set<OhlcAggregate>();
    public DbSet<IndexValue> IndexValues => Set<IndexValue>();
    public DbSet<IndexWeight> IndexWeights => Set<IndexWeight>();
    public DbSet<IndexCandle> IndexOhlc => Set<IndexCandle>();
    public DbSet<WatchlistEntry> Watchlist => Set<WatchlistEntry>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<League>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Item>().HasIndex(x => x.Key).IsUnique();
        b.Entity<Item>().HasIndex(x => x.Category);
        b.Entity<PriceSnapshot>().HasIndex(x => new { x.LeagueId, x.ItemId, x.TimestampUtc });
        b.Entity<OhlcAggregate>().HasIndex(x => new { x.LeagueId, x.ItemId, x.Interval, x.PeriodStartUtc }).IsUnique();
        b.Entity<IndexValue>().HasIndex(x => new { x.LeagueId, x.IndexKey, x.TimestampUtc }).IsUnique();
        b.Entity<IndexWeight>().HasIndex(x => new { x.LeagueId, x.IndexKey, x.EffectiveDateUtc, x.ItemId }).IsUnique();
        b.Entity<IndexCandle>().HasIndex(x => new { x.LeagueId, x.IndexKey, x.Interval, x.PeriodStartUtc }).IsUnique();
        b.Entity<WatchlistEntry>().HasIndex(x => new { x.UserId, x.ItemId, x.LeagueId }).IsUnique();
    }
}
