namespace Ridgeline.Domain.Quotes;

public enum FlagKind
{
    LowConfidence,
    ExpiredContract,
    UnknownProduct,
    DiscontinuedProduct,
    UnknownCustomer,
    PartNotInStockApi,
    OutOfStock,
    InsufficientStock,
    StaleStock,
    StockUnavailable,
    StalePricing,
    PriceChanged,
    NoApproverAvailable,
}
