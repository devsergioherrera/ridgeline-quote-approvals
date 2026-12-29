namespace Ridgeline.Domain.Rules;

public sealed class RuleEngine(IReadOnlyList<Rule> rules)
{
    public Rule? FirstMatch(RuleKind kind, IReadOnlyDictionary<Metric, decimal> facts) =>
        Matching(kind, facts).FirstOrDefault();

    public IReadOnlyList<Rule> AllMatches(RuleKind kind, IReadOnlyDictionary<Metric, decimal> facts) =>
        [.. Matching(kind, facts)];

    private IEnumerable<Rule> Matching(RuleKind kind, IReadOnlyDictionary<Metric, decimal> facts) =>
        rules
            .Where(rule => rule.Kind == kind && rule.Matches(facts))
            .OrderBy(rule => rule.Priority)
            .ThenBy(rule => rule.Id.Value);
}
