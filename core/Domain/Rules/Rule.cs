using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Users;

namespace Ridgeline.Domain.Rules;

public sealed class Rule
{
    private readonly List<RuleCondition> _conditions = [];

    private Rule()
    {
    }

    public Rule(RuleDefinition definition) => Apply(definition);

    public RuleId Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public RuleKind Kind { get; private set; }

    public int Priority { get; private set; }

    public UserRole? RequiredRole { get; private set; }

    public FlagKind? FlagKind { get; private set; }

    public bool IsActive { get; private set; }

    public IReadOnlyList<RuleCondition> Conditions => _conditions;

    /// <summary>All conditions must hold. Write two rules to express "or".</summary>
    public bool Matches(IReadOnlyDictionary<Metric, decimal> facts) =>
        IsActive && _conditions.TrueForAll(condition => condition.IsMetBy(facts));

    public void Apply(RuleDefinition definition)
    {
        Validate(definition);
        Name = definition.Name.Trim();
        Kind = definition.Kind;
        Priority = definition.Priority;
        RequiredRole = definition.RequiredRole;
        FlagKind = definition.FlagKind;
        IsActive = definition.IsActive;
        _conditions.Clear();
        _conditions.AddRange(definition.Conditions);
    }

    public override string ToString() =>
        $"{Name} [{Kind}, priority {Priority}, {(IsActive ? "active" : "inactive")}] "
        + $"{string.Join(" and ", _conditions)} => {RequiredRole?.ToString() ?? FlagKind?.ToString() ?? "duplicate"}";

    private static void Validate(RuleDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(definition.Name))
        {
            throw new InvalidInputException("A rule needs a name.");
        }

        if (definition.Conditions.Count == 0)
        {
            throw new InvalidInputException("A rule needs at least one condition.");
        }

        bool isFlagRule = definition.Kind is RuleKind.LineFlag or RuleKind.QuoteFlag;
        if (isFlagRule != definition.FlagKind.HasValue)
        {
            throw new InvalidInputException("Flag rules, and only flag rules, need a flag kind.");
        }

        if (definition.Kind == RuleKind.Approval != definition.RequiredRole.HasValue)
        {
            throw new InvalidInputException("Approval rules, and only approval rules, need a required role.");
        }

        if (definition.RequiredRole == UserRole.QuoteSpecialist)
        {
            throw new InvalidInputException("A specialist already reviews every quote. Deactivate the rule instead.");
        }

        IReadOnlySet<Metric> allowed = MetricsByRuleKind.For(definition.Kind);
        foreach (RuleCondition condition in definition.Conditions)
        {
            if (!allowed.Contains(condition.Metric))
            {
                throw new InvalidInputException($"{condition.Metric} is not measured for {definition.Kind} rules.");
            }
        }
    }
}
