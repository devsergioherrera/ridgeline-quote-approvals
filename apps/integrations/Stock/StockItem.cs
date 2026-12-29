namespace Ridgeline.Integrations.Stock;

public sealed record StockItem(string PartNumber, IReadOnlyDictionary<string, int> Warehouses, DateTimeOffset AsOf);
