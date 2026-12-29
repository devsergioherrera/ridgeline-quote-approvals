using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Api.Contracts;

public sealed record QuoteLineResponse(
    int Line,
    string PartNumber,
    string Description,
    int Quantity,
    decimal ExtractionConfidence,
    decimal? ListPrice,
    decimal? UnitPrice,
    PriceSource PriceSource,
    StockStatus StockStatus,
    int? StockTotal,
    DateTimeOffset? StockAsOf)
{
    public static QuoteLineResponse From(QuoteLine line) => new(
        line.Line, line.PartNumber.Value, line.Description, line.Quantity, line.ExtractionConfidence, line.ListPrice,
        line.UnitPrice, line.PriceSource, line.StockStatus, line.StockTotal, line.StockAsOf);
}
