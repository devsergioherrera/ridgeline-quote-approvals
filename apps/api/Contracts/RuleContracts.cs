using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Api.Contracts;

public sealed record RuleConditionContract(Metric Metric, ComparisonOperator Comparison, decimal Value);

public sealed record RuleRequest(
    string Name,
    RuleKind Kind,
    int Priority,
    UserRole? RequiredRole,
    FlagKind? FlagKind,
    bool IsActive,
    IReadOnlyList<RuleConditionContract> Conditions)
{
    public RuleDefinition ToDefinition() => new(
        Name, Kind, Priority, RequiredRole, FlagKind, IsActive,
        [.. Conditions.Select(condition => new RuleCondition(condition.Metric, condition.Comparison, condition.Value))]);
}

public sealed record RuleResponse(
    int Id,
    string Name,
    RuleKind Kind,
    int Priority,
    UserRole? RequiredRole,
    FlagKind? FlagKind,
    bool IsActive,
    IReadOnlyList<RuleConditionContract> Conditions)
{
    public static RuleResponse From(Rule rule) => new(
        rule.Id.Value, rule.Name, rule.Kind, rule.Priority, rule.RequiredRole, rule.FlagKind, rule.IsActive,
        [.. rule.Conditions.Select(condition =>
            new RuleConditionContract(condition.Metric, condition.Comparison, condition.Value))]);
}
