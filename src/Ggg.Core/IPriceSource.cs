namespace Ggg.Core;

public record PriceQuote(
    string ItemKey,
    string Name,
    string Category,
    decimal PriceDivine,
    decimal Volume,
    DateTime TimestampUtc,
    string? IconUrl = null);

public interface IPriceSource
{
    string Name { get; }
    Task<IReadOnlyList<PriceQuote>> GetQuotesAsync(string league, CancellationToken ct);
}

public interface ILeagueDiscovery
{
    Task<string?> GetCurrentLeagueAsync(CancellationToken ct);
}
