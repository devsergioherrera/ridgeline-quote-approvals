namespace Ridgeline.Domain.Quotes;

public sealed record StockReading(StockStatus Status, int? Total, DateTimeOffset? AsOf)
{
    public static readonly StockReading NotFound = new(StockStatus.NotFound, null, null);
    public static readonly StockReading Unavailable = new(StockStatus.Unavailable, null, null);

    public static StockReading Found(int total, DateTimeOffset asOf) => new(StockStatus.Found, total, asOf);
}
