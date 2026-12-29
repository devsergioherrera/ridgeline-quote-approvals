using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Tests.Fakes;

public sealed class InMemoryRules : IRuleRepository
{
    private readonly List<Rule> _rules = [.. DefaultRules.Create()];

    public Task<IReadOnlyList<Rule>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Rule>>(_rules);

    public Task<Rule?> FindAsync(RuleId id, CancellationToken cancellationToken) =>
        Task.FromResult(_rules.Find(rule => rule.Id == id));

    public void Add(Rule rule) => _rules.Add(rule);
}
