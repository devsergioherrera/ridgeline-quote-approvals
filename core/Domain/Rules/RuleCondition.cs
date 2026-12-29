namespace Ridgeline.Domain.Rules;

public sealed class RuleCondition
{
    private RuleCondition()
    {
    }

    public RuleCondition(Metric metric, ComparisonOperator comparison, decimal value)
    {
        Metric = metric;
        Comparison = comparison;
        Value = value;
    }

    public int Id { get; private set; }

    public Metric Metric { get; private set; }

    public ComparisonOperator Comparison { get; private set; }

    public decimal Value { get; private set; }

    /// <summary>A metric that could not be measured never satisfies a condition.</summary>
    public bool IsMetBy(IReadOnlyDictionary<Metric, decimal> facts) =>
        facts.TryGetValue(Metric, out decimal actual) && Comparison switch
        {
            ComparisonOperator.LessThan => actual < Value,
            ComparisonOperator.LessThanOrEqual => actual <= Value,
            ComparisonOperator.GreaterThan => actual > Value,
            ComparisonOperator.GreaterThanOrEqual => actual >= Value,
            _ => throw new InvalidOperationException($"Unsupported operator {Comparison}."),
        };

    public override string ToString() =>
        FormattableString.Invariant($"{Metric} {Comparison} {Value}");
}
