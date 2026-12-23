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

public class WatchlistEntry
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public int ItemId { get; set; }
    public int LeagueId { get; set; }
}
