using Microsoft.EntityFrameworkCore;

namespace Ggg.Data;

// Idempotent DDL for databases created before a table was added to the model.
// EnsureCreated does not add tables to an existing database. Replace with EF migrations later.
public static class SchemaUpgrades
{
    public static async Task EnsureAsync(MarketDbContext db, CancellationToken ct)
    {
        await db.Database.ExecuteSqlRawAsync(
            "CREATE TABLE IF NOT EXISTS \"Ohlc\" (" +
            "\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_Ohlc\" PRIMARY KEY AUTOINCREMENT, " +
            "\"LeagueId\" INTEGER NOT NULL, " +
            "\"ItemId\" INTEGER NOT NULL, " +
            "\"Interval\" INTEGER NOT NULL, " +
            "\"PeriodStartUtc\" TEXT NOT NULL, " +
            "\"Open\" TEXT NOT NULL, " +
            "\"High\" TEXT NOT NULL, " +
            "\"Low\" TEXT NOT NULL, " +
            "\"Close\" TEXT NOT NULL, " +
            "\"VolumeAvg\" TEXT NOT NULL, " +
            "\"VolumeClose\" TEXT NOT NULL, " +
            "\"PointCount\" INTEGER NOT NULL);", ct);

        await db.Database.ExecuteSqlRawAsync(
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Ohlc_LeagueId_ItemId_Interval_PeriodStartUtc\" " +
            "ON \"Ohlc\" (\"LeagueId\", \"ItemId\", \"Interval\", \"PeriodStartUtc\");", ct);
    }
}
