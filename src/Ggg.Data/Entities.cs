using Ggg.Core;

namespace Ggg.Data;

public class League
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class Item
{
    public int Id { get; set; }
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string? IconUrl { get; set; }
}

public class PriceSnapshot
{
    public long Id { get; set; }
    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public int LeagueId { get; set; }
    public League League { get; set; } = null!;
    public DateTime TimestampUtc { get; set; }
    public decimal PriceDivine { get; set; }
    public decimal Volume { get; set; }
    public string Source { get; set; } = "";
}

public class OhlcAggregate
{
    public long Id { get; set; }
    public int LeagueId { get; set; }
    public int ItemId { get; set; }
    public OhlcInterval Interval { get; set; }
    public DateTime PeriodStartUtc { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public decimal VolumeAvg { get; set; }
    public decimal VolumeClose { get; set; }
    public int PointCount { get; set; }
}

public class IndexValue
{
    public long Id { get; set; }
    public int LeagueId { get; set; }
    public string IndexKey { get; set; } = "";
    public DateTime TimestampUtc { get; set; }
    public decimal Value { get; set; }
    public int ConstituentCount { get; set; }
}

public class IndexWeight
{
    public long Id { get; set; }
    public int LeagueId { get; set; }
    public string IndexKey { get; set; } = "";
    public DateTime EffectiveDateUtc { get; set; }
    public int ItemId { get; set; }
    public decimal Weight { get; set; }
}

public class IndexCandle
{
    public long Id { get; set; }
    public int LeagueId { get; set; }
    public string IndexKey { get; set; } = "";
    public OhlcInterval Interval { get; set; }
    public DateTime PeriodStartUtc { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public int PointCount { get; set; }
}

public class WatchlistEntry
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public int ItemId { get; set; }
    public int LeagueId { get; set; }
}
