using Ridgeline.Domain.Common;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Application.Ports;

public interface IRuleRepository
{
    Task<IReadOnlyList<Rule>> ListAsync(CancellationToken cancellationToken);

    Task<Rule?> FindAsync(RuleId id, CancellationToken cancellationToken);

    void Add(Rule rule);
}
