using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Users;

namespace Ridgeline.Domain.Rules;

public sealed record RuleDefinition(
    string Name,
    RuleKind Kind,
    int Priority,
    UserRole? RequiredRole,
    FlagKind? FlagKind,
    bool IsActive,
    IReadOnlyList<RuleCondition> Conditions);
