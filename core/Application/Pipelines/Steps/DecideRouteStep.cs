using Ridgeline.Application.Ports;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Application.Pipelines.Steps;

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
