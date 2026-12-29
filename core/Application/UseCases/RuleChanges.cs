using Ridgeline.Application.Ports;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Application.UseCases;

public sealed class RuleService(
    IRuleRepository rules, IUserRepository users, IAuditLog auditLog, IUnitOfWork unitOfWork, TimeProvider time)
{
    public Task<IReadOnlyList<Rule>> ListAsync(CancellationToken cancellationToken) => rules.ListAsync(cancellationToken);

    public async Task<Rule> CreateAsync(RuleDefinition definition, UserId userId, CancellationToken cancellationToken)
    {
        await EnsureMayEditAsync(userId, cancellationToken);
        Rule rule = new(definition);
        rules.Add(rule);
        Audit(AuditAction.RuleCreated, userId, rule.Name, null, rule);
        await unitOfWork.SaveAsync(cancellationToken);
        return rule;
    }

    public async Task<Rule> ChangeAsync(
        RuleId ruleId, RuleDefinition definition, UserId userId, CancellationToken cancellationToken)
    {
        await EnsureMayEditAsync(userId, cancellationToken);
        Rule rule = await rules.FindAsync(ruleId, cancellationToken)
            ?? throw new EntityNotFoundException($"Rule {ruleId} was not found.");
        string before = rule.ToString();
        rule.Apply(definition);
        Audit(AuditAction.RuleChanged, userId, ruleId.ToString(), before, rule);
        await unitOfWork.SaveAsync(cancellationToken);
        return rule;
    }

    /// <summary>Fills an empty database with the current policy. Does nothing afterwards.</summary>
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if ((await rules.ListAsync(cancellationToken)).Count > 0)
        {
            return;
        }

        foreach (Rule rule in DefaultRules.Create())
        {
            rules.Add(rule);
            Audit(AuditAction.RuleCreated, null, rule.Name, null, rule);
        }

        await unitOfWork.SaveAsync(cancellationToken);
    }

    private async Task EnsureMayEditAsync(UserId userId, CancellationToken cancellationToken)
    {
        User? user = await users.FindAsync(userId, cancellationToken);
        if (user?.Role is not (UserRole.VpSales or UserRole.SalesOperationsDirector))
        {
            throw new ForbiddenActionException("Only the VP of Sales or the sales operations director can change rules.");
        }
    }

    private void Audit(AuditAction action, UserId? actor, string key, string? before, Rule rule) =>
        auditLog.Add(new AuditEntry
        {
            OccurredAt = time.GetUtcNow(),
            ActorId = actor,
            EntityType = AuditEntityType.Rule,
            EntityKey = key,
            Action = action,
            Field = "rule",
            ValueBefore = before,
            ValueAfter = rule.ToString(),
        });
}
