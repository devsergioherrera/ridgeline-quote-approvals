using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;

namespace Ridgeline.Domain.Quotes;

public sealed class QuoteLine
{
    private QuoteLine()
    {
    }

    internal QuoteLine(DraftLine draft)
    {
        Line = draft.Line;
        PartNumber = draft.PartNumber;
        Description = draft.Description;
        Quantity = draft.Quantity;
        Unit = draft.Unit;
        ExtractionConfidence = draft.ExtractionConfidence;
    }

    public long Id { get; private set; }

    public int Line { get; private set; }

    public PartNumber PartNumber { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public int Quantity { get; private set; }

    public string Unit { get; private set; } = string.Empty;

    public decimal ExtractionConfidence { get; private set; }

    public decimal? ListPrice { get; private set; }

    public decimal? UnitPrice { get; private set; }

    public PriceSource PriceSource { get; private set; }

    public StockStatus StockStatus { get; private set; }

    public int? StockTotal { get; private set; }

    public DateTimeOffset? StockAsOf { get; private set; }

    internal void SetPrice(LinePrice price)
    {
        ListPrice = price.ListPrice;
        UnitPrice = price.UnitPrice;
        PriceSource = price.Source;
    }

    internal void SetStock(StockReading reading)
    {
        StockStatus = reading.Status;
        StockTotal = reading.Total;
        StockAsOf = reading.AsOf;
    }
}
