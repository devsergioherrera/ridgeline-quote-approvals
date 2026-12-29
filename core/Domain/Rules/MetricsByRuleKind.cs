namespace Ridgeline.Domain.Rules;

/// <summary>Stops a rule from using a metric that is never measured for its kind, because it would silently never match.</summary>
public static class MetricsByRuleKind
{
    private static readonly HashSet<Metric> Approval = [Metric.EffectiveDiscountPct, Metric.NetTotal];
    private static readonly HashSet<Metric> LineFlag =
        [Metric.ExtractionConfidence, Metric.TotalStock, Metric.StockShortage, Metric.StockAgeHours];
    private static readonly HashSet<Metric> QuoteFlag =
        [Metric.ExportAgeHours, Metric.EffectiveDiscountPct, Metric.NetTotal];
    private static readonly HashSet<Metric> Duplicate = [Metric.HoursSinceOriginal];

    public static IReadOnlySet<Metric> For(RuleKind kind) => kind switch
    {
        RuleKind.Approval => Approval,
        RuleKind.LineFlag => LineFlag,
        RuleKind.QuoteFlag => QuoteFlag,
        RuleKind.Duplicate => Duplicate,
        _ => throw new InvalidOperationException($"Unsupported rule kind {kind}."),
    };
}
