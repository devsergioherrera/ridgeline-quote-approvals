using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Users;

namespace Ridgeline.Domain.Rules;

/// <summary>
/// The policy in data/approval_rules.md, used once to fill an empty database.
/// After that, the RULE and RULE_CONDITION tables are the only source.
/// </summary>
public static class DefaultRules
{
    public static IReadOnlyList<Rule> Create() =>
    [
        Approval("Discount over 25%", 10, UserRole.VpSales,
            new RuleCondition(Metric.EffectiveDiscountPct, ComparisonOperator.GreaterThan, 25m)),
        Approval("Discount over 15%", 20, UserRole.RegionalManager,
            new RuleCondition(Metric.EffectiveDiscountPct, ComparisonOperator.GreaterThan, 15m)),
        Approval("Net total of $25,000 or more", 30, UserRole.RegionalManager,
            new RuleCondition(Metric.NetTotal, ComparisonOperator.GreaterThanOrEqual, 25_000m)),
        Flag("Low extraction confidence", RuleKind.LineFlag, 10, FlagKind.LowConfidence,
            new RuleCondition(Metric.ExtractionConfidence, ComparisonOperator.LessThan, 0.85m)),
        Flag("Out of stock everywhere", RuleKind.LineFlag, 20, FlagKind.OutOfStock,
            new RuleCondition(Metric.TotalStock, ComparisonOperator.LessThanOrEqual, 0m)),
        Flag("Not enough stock", RuleKind.LineFlag, 30, FlagKind.InsufficientStock,
            new RuleCondition(Metric.TotalStock, ComparisonOperator.GreaterThan, 0m),
            new RuleCondition(Metric.StockShortage, ComparisonOperator.GreaterThan, 0m)),
        Flag("Stock reading older than 24 hours", RuleKind.LineFlag, 40, FlagKind.StaleStock,
            new RuleCondition(Metric.StockAgeHours, ComparisonOperator.GreaterThan, 24m)),
        Flag("Reporting export older than 36 hours", RuleKind.QuoteFlag, 10, FlagKind.StalePricing,
            new RuleCondition(Metric.ExportAgeHours, ComparisonOperator.GreaterThan, 36m)),
        new Rule(new RuleDefinition("Same draft within 24 hours", RuleKind.Duplicate, 10, null, null, true,
            [new RuleCondition(Metric.HoursSinceOriginal, ComparisonOperator.LessThanOrEqual, 24m)])),
    ];

    private static Rule Approval(string name, int priority, UserRole role, params RuleCondition[] conditions) =>
        new(new RuleDefinition(name, RuleKind.Approval, priority, role, null, true, conditions));

    private static Rule Flag(string name, RuleKind kind, int priority, FlagKind flag, params RuleCondition[] conditions) =>
        new(new RuleDefinition(name, kind, priority, null, flag, true, conditions));
}
