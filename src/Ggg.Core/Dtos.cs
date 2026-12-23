namespace Ggg.Core;

public record QuoteDto(
    string ItemKey,
    string Name,
    string Category,
    decimal PriceDivine,
    decimal Volume,
    decimal? Change24hPercent,
    bool LowLiquidity,
    DateTime TimestampUtc);

public record HistoryPointDto(DateTime TimestampUtc, decimal PriceDivine, decimal Volume);
