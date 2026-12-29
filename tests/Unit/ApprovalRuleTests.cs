using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Tests.Unit;

[Trait("Size", "Small")]
public sealed class ApprovalRuleTests
{
    [Fact(DisplayName = "A small discount and small total need only a specialist")]
    public void SmallQuoteNeedsOnlySpecialist() => Assert.Null(RequiredRole(8m, 435m));

    [Fact(DisplayName = "A discount over 15% goes to the regional manager")]
    public void DiscountOver15GoesToManager() => Assert.Equal(UserRole.RegionalManager, RequiredRole(15.01m, 100m));

    [Fact(DisplayName = "A total of $25,000 or more goes to the regional manager")]
    public void LargeTotalGoesToManager()
    {
        Assert.Null(RequiredRole(5m, 24_999.99m));
        Assert.Equal(UserRole.RegionalManager, RequiredRole(5m, 25_000m));
    }

    [Fact(DisplayName = "A discount over 25% goes to the VP, even on large totals")]
    public void DiscountOver25GoesToVp()
    {
        Assert.Equal(UserRole.VpSales, RequiredRole(25.01m, 100m));
        Assert.Equal(UserRole.VpSales, RequiredRole(30m, 90_000m));
    }

    [Fact(DisplayName = "Exactly 15% discount still needs only a specialist")]
    public void Exactly15NeedsOnlySpecialist() => Assert.Null(RequiredRole(15m, 100m));

    [Fact(DisplayName = "Exactly 25% discount still goes to the regional manager")]
    public void Exactly25GoesToManager() => Assert.Equal(UserRole.RegionalManager, RequiredRole(25m, 100m));

    [Fact(DisplayName = "Changing a rule's limit changes who approves")]
    public void ChangingLimitChangesApprover()
    {
        List<Rule> rules = [.. DefaultRules.Create()];
        Rule managerRule = rules.Single(rule => rule.Name == "Discount over 15%");
        managerRule.Apply(new RuleDefinition(managerRule.Name, RuleKind.Approval, managerRule.Priority,
            UserRole.RegionalManager, null, true,
            [new RuleCondition(Metric.EffectiveDiscountPct, ComparisonOperator.GreaterThan, 10m)]));

        Assert.Equal(UserRole.RegionalManager, RequiredRole(12m, 100m, rules));
    }

    private static UserRole? RequiredRole(decimal discount, decimal netTotal, IReadOnlyList<Rule>? rules = null) =>
        new RuleEngine(rules ?? DefaultRules.Create()).FirstMatch(RuleKind.Approval, new Dictionary<Metric, decimal>
        {
            [Metric.EffectiveDiscountPct] = discount,
            [Metric.NetTotal] = netTotal,
        })?.RequiredRole;
}
