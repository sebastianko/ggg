using Ggg.Core;

namespace Ggg.Collector;

// Dane przykładowe (placeholder). Zastąpić implementacjami poe.ninja / API GGG po weryfikacji ToS (ADR-001).
public class SamplePriceSource : IPriceSource
{
    private static readonly (string Key, string Name, string Category, decimal Base)[] Items =
    [
        ("divine-orb", "Divine Orb", "Currency", 1m),
        ("exalted-orb", "Exalted Orb", "Currency", 0.01m),
        ("chaos-orb", "Chaos Orb", "Currency", 0.02m),
        ("omen-of-light", "Omen of Light", "Omens", 0.15m),
        ("greater-rune", "Greater Rune", "Runes", 0.05m),
        ("essence-of-flames", "Essence of Flames", "Essences", 0.03m)
    ];

    public string Name => "sample";

    public Task<IReadOnlyList<PriceQuote>> GetQuotesAsync(string league, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        IReadOnlyList<PriceQuote> quotes = Items
            .Select(i => new PriceQuote(
                i.Key, i.Name, i.Category,
                Math.Round(i.Base * (decimal)(0.9 + Random.Shared.NextDouble() * 0.2), 4),
                Random.Shared.Next(5, 2000),
                now))
            .ToList();
        return Task.FromResult(quotes);
    }
}
