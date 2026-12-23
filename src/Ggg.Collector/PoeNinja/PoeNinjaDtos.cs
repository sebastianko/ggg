namespace Ggg.Collector.PoeNinja;

public class NinjaLeague
{
    public string Id { get; set; } = "";
    public string? Name { get; set; }
}

public class NinjaOverview
{
    public NinjaCore? Core { get; set; }
    public List<NinjaItem>? Items { get; set; }
    public List<NinjaLine>? Lines { get; set; }
}

public class NinjaCore
{
    public string? Primary { get; set; }
    public string? Secondary { get; set; }
    public Dictionary<string, decimal>? Rates { get; set; }
    public List<NinjaItem>? Items { get; set; }
}

public class NinjaItem
{
    public string Id { get; set; } = "";
    public string? Name { get; set; }
    public string? Category { get; set; }
    public string? Image { get; set; }
    public string? DetailsId { get; set; }
}

public class NinjaLine
{
    public string Id { get; set; } = "";
    public decimal PrimaryValue { get; set; }
    public decimal VolumePrimaryValue { get; set; }
    public string? MaxVolumeCurrency { get; set; }
}
