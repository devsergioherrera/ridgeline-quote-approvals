using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Application.Pipelines.Steps;

public static class FlagReasons
{
    public static string Describe(Rule rule, IReadOnlyDictionary<Metric, decimal> facts) => rule.FlagKind switch
    {
        FlagKind.LowConfidence => FormattableString.Invariant($"extraction confidence {facts[Metric.ExtractionConfidence]:0.00}"),
        FlagKind.OutOfStock => "out of stock in all warehouses",
        FlagKind.InsufficientStock => FormattableString.Invariant(
            $"only {facts[Metric.TotalStock]:0} in stock, {facts[Metric.StockShortage]:0} short"),
        FlagKind.StaleStock => FormattableString.Invariant($"stock reading is {facts[Metric.StockAgeHours]:0.0} hours old"),
        FlagKind.StalePricing => FormattableString.Invariant($"reporting data is {facts[Metric.ExportAgeHours]:0.0} hours old"),
        _ => rule.Name,
    };
}
