using Microsoft.EntityFrameworkCore;

namespace Ggg.Data;

// Idempotent DDL for databases created before a table was added to the model.
// EnsureCreated does not add tables to an existing database. Replace with EF migrations later.
public static class SchemaUpgrades
{
    public static async Task EnsureAsync(MarketDbContext db, CancellationToken ct)
    {
        await Run(db, ct,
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
            "\"PointCount\" INTEGER NOT NULL);");

        await Run(db, ct,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Ohlc_LeagueId_ItemId_Interval_PeriodStartUtc\" " +
            "ON \"Ohlc\" (\"LeagueId\", \"ItemId\", \"Interval\", \"PeriodStartUtc\");");

        await Run(db, ct,
            "CREATE TABLE IF NOT EXISTS \"IndexValues\" (" +
            "\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_IndexValues\" PRIMARY KEY AUTOINCREMENT, " +
            "\"LeagueId\" INTEGER NOT NULL, " +
            "\"IndexKey\" TEXT NOT NULL, " +
            "\"TimestampUtc\" TEXT NOT NULL, " +
            "\"Value\" TEXT NOT NULL, " +
            "\"ConstituentCount\" INTEGER NOT NULL);");

        await Run(db, ct,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_IndexValues_LeagueId_IndexKey_TimestampUtc\" " +
            "ON \"IndexValues\" (\"LeagueId\", \"IndexKey\", \"TimestampUtc\");");

        await Run(db, ct,
            "CREATE TABLE IF NOT EXISTS \"IndexWeights\" (" +
            "\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_IndexWeights\" PRIMARY KEY AUTOINCREMENT, " +
            "\"LeagueId\" INTEGER NOT NULL, " +
            "\"IndexKey\" TEXT NOT NULL, " +
            "\"EffectiveDateUtc\" TEXT NOT NULL, " +
            "\"ItemId\" INTEGER NOT NULL, " +
            "\"Weight\" TEXT NOT NULL);");

        await Run(db, ct,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_IndexWeights_LeagueId_IndexKey_EffectiveDateUtc_ItemId\" " +
            "ON \"IndexWeights\" (\"LeagueId\", \"IndexKey\", \"EffectiveDateUtc\", \"ItemId\");");

        await Run(db, ct,
            "CREATE TABLE IF NOT EXISTS \"IndexOhlc\" (" +
            "\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_IndexOhlc\" PRIMARY KEY AUTOINCREMENT, " +
            "\"LeagueId\" INTEGER NOT NULL, " +
            "\"IndexKey\" TEXT NOT NULL, " +
            "\"Interval\" INTEGER NOT NULL, " +
            "\"PeriodStartUtc\" TEXT NOT NULL, " +
            "\"Open\" TEXT NOT NULL, " +
            "\"High\" TEXT NOT NULL, " +
            "\"Low\" TEXT NOT NULL, " +
            "\"Close\" TEXT NOT NULL, " +
            "\"PointCount\" INTEGER NOT NULL);");

        await Run(db, ct,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_IndexOhlc_LeagueId_IndexKey_Interval_PeriodStartUtc\" " +
            "ON \"IndexOhlc\" (\"LeagueId\", \"IndexKey\", \"Interval\", \"PeriodStartUtc\");");
    }

    private static Task Run(MarketDbContext db, CancellationToken ct, string sql) =>
        db.Database.ExecuteSqlRawAsync(sql, ct);
}
