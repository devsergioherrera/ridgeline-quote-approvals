using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Users;

namespace Ridgeline.Domain.Rules;

public enum RuleKind
{
    /// <summary>The first match, by priority, decides who approves.</summary>
    Approval,

    /// <summary>Every match raises a flag on one line.</summary>
    LineFlag,

    /// <summary>Every match raises a flag on the whole quote.</summary>
    QuoteFlag,

    /// <summary>A match confirms that a repeated draft is a duplicate.</summary>
    Duplicate,
}

public enum Metric
{
    EffectiveDiscountPct,
    NetTotal,
    ExtractionConfidence,
    TotalStock,
    StockShortage,
    StockAgeHours,
    ExportAgeHours,
    HoursSinceOriginal,
}

public enum ComparisonOperator
{
    LessThan,
    LessThanOrEqual,
    GreaterThan,
    GreaterThanOrEqual,
}

public sealed record RuleDefinition(
    string Name,
    RuleKind Kind,
    int Priority,
    UserRole? RequiredRole,
    FlagKind? FlagKind,
    bool IsActive,
    IReadOnlyList<RuleCondition> Conditions);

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
