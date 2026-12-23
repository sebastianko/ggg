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

public record PointDto(DateTime TimeUtc, decimal Value);

public record OverlayDto(string Name, List<PointDto> Points);

public record OhlcPointDto(DateTime TimeUtc, decimal Open, decimal High, decimal Low, decimal Close, decimal Volume);
