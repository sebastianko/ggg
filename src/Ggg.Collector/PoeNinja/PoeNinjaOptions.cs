namespace Ggg.Collector.PoeNinja;

public class PoeNinjaOptions
{
    public string BaseUrl { get; set; } = "https://poe.ninja/poe2/api/economy";

    // Dokumentacja poe.ninja wymaga opisowego User-Agent z danymi kontaktowymi. Ustaw w≈Çasny kontakt.
    public string UserAgent { get; set; } = "GggMarket/0.1 (+https://github.com/sebastianko/ggg)";

    public int RequestDelaySeconds { get; set; } = 3;

    public string[] Types { get; set; } =
    [
        "Currency", "Fragments", "Abyss", "UncutGems", "LineageSupportGems", "Essences",
        "SoulCores", "Idols", "Runes", "Ritual", "Expedition", "Delirium", "Breach",
        "Verisium", "Forgemarks"
    ];
}
