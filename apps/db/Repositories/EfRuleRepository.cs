using Microsoft.EntityFrameworkCore;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Persistence.Repositories;

public sealed class EfRuleRepository(RidgelineDbContext db) : IRuleRepository
{
    public async Task<IReadOnlyList<Rule>> ListAsync(CancellationToken cancellationToken) =>
        await db.Rules.Include(rule => rule.Conditions)
            .OrderBy(rule => rule.Kind).ThenBy(rule => rule.Priority)
            .ToListAsync(cancellationToken);

    public Task<Rule?> FindAsync(RuleId id, CancellationToken cancellationToken) =>
        db.Rules.Include(rule => rule.Conditions).FirstOrDefaultAsync(rule => rule.Id == id, cancellationToken);

    public void Add(Rule rule) => db.Rules.Add(rule);
}
