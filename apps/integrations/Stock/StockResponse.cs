namespace Ridgeline.Integrations.Stock;

public sealed record StockResponse(IReadOnlyList<StockItem> Items, IReadOnlyList<string> NotFound);
