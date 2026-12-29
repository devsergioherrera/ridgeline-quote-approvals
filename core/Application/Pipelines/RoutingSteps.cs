using Ridgeline.Application.Ports;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Application.Pipelines;

public sealed class DecideRouteStep(IUserRepository users) : IQuoteStep
{
    public async Task ExecuteAsync(QuoteContext context, CancellationToken cancellationToken)
    {
        Rule? rule = context.Rules.FirstMatch(RuleKind.Approval, ApprovalFacts.For(context.Quote));
        if (rule?.RequiredRole is not UserRole role)
        {
            context.Quote.SetRoute(new ApprovalRoute(null, null, null, "Specialist only"), context.RecordedAt);
            return;
        }

        IReadOnlyList<User> allUsers = await users.ListAsync(cancellationToken);
        User? approver = ApproverSelector.Select(role, context.Customer?.Region, allUsers, context.PolicyToday);
        if (approver is null)
        {
            context.RaiseFlag(FlagKind.NoApproverAvailable, null, $"no {role} or backup is available", rule, repeat: true);
        }

        string explanation = $"{rule.Name}: needs {role}"
            + (approver is not null && approver.Role != role ? $", covered by backup {approver.Id}" : string.Empty);
        context.Quote.SetRoute(new ApprovalRoute(role, approver?.Id, rule.Id, explanation), context.RecordedAt);
    }
}

public static class ApprovalFacts
{
    public static Dictionary<Metric, decimal> For(Quote quote)
    {
        Dictionary<Metric, decimal> facts = [];
        if (quote.EffectiveDiscountPct is decimal discount)
        {
            facts[Metric.EffectiveDiscountPct] = discount;
        }

        if (quote.NetTotal is decimal netTotal)
        {
            facts[Metric.NetTotal] = netTotal;
        }

        return facts;
    }
}

public sealed class SendToSpecialistStep : IQuoteStep
{
    public Task ExecuteAsync(QuoteContext context, CancellationToken cancellationToken)
    {
        context.Quote.SendToSpecialist(context.RecordedAt);
        return Task.CompletedTask;
    }
}

public sealed class AssignApproverStep : IQuoteStep
{
    public Task ExecuteAsync(QuoteContext context, CancellationToken cancellationToken)
    {
        // The specialist signed something different from what we see now, so a specialist must look again.
        if (context.HasNewFlags || context.Quote.ApproverId is null)
        {
            context.Quote.SendToSpecialist(context.RecordedAt);
        }
        else
        {
            context.Quote.AssignApprover(context.RecordedAt);
        }

        return Task.CompletedTask;
    }
}
