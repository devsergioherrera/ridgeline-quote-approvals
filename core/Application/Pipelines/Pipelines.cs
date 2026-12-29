using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Application.Pipelines;

/// <summary>Runs once for every saved draft. Add, remove or reorder steps here.</summary>
public sealed class DraftReceivedPipeline(
    DetectDuplicateStep detectDuplicate,
    PriceLinesStep priceLines,
    CheckStockStep checkStock,
    RaiseRuleFlagsStep raiseRuleFlags,
    DecideRouteStep decideRoute,
    SendToSpecialistStep sendToSpecialist)
    : QuotePipeline(
        QuoteStatus.Received,
        [detectDuplicate, priceLines, checkStock, raiseRuleFlags, decideRoute, sendToSpecialist]);

/// <summary>Checks everything again with current data after a specialist signs, then assigns the approver.</summary>
public sealed class ApproverRequiredPipeline(
    PriceLinesStep priceLines,
    CheckStockStep checkStock,
    RaiseRuleFlagsStep raiseRuleFlags,
    DecideRouteStep decideRoute,
    AssignApproverStep assignApprover)
    : QuotePipeline(
        QuoteStatus.NeedsApproverCheck,
        [priceLines, checkStock, raiseRuleFlags, decideRoute, assignApprover]);

/// <summary>Runs its steps in order. <paramref name="handles"/> is the status that asks for this pipeline.</summary>
public abstract class QuotePipeline(QuoteStatus handles, IReadOnlyList<IQuoteStep> steps)
{
    public QuoteStatus Handles { get; } = handles;

    public async Task RunAsync(QuoteContext context, CancellationToken cancellationToken)
    {
        foreach (IQuoteStep step in steps)
        {
            if (context.IsFinished)
            {
                return;
            }

            await step.ExecuteAsync(context, cancellationToken);
        }
    }
}

public interface IQuoteStep
{
    Task ExecuteAsync(QuoteContext context, CancellationToken cancellationToken);
}

/// <summary>What the steps of one pipeline run share.</summary>
public sealed class QuoteContext(Quote quote, RuleEngine rules, DateTimeOffset policyNow, DateTimeOffset recordedAt)
{
    public Quote Quote { get; } = quote;

    public RuleEngine Rules { get; } = rules;

    /// <summary>Time used to apply the policy.</summary>
    public DateTimeOffset PolicyNow { get; } = policyNow;

    /// <summary>Real time, used for the audit.</summary>
    public DateTimeOffset RecordedAt { get; } = recordedAt;

    public DateOnly PolicyToday => DateOnly.FromDateTime(PolicyNow.DateTime);

    public Customer? Customer { get; set; }

    public bool HasNewFlags { get; private set; }

    /// <summary>When true, the remaining steps do not run.</summary>
    public bool IsFinished { get; private set; }

    public void Finish() => IsFinished = true;

    public void RaiseFlag(FlagKind kind, int? line, string reason, Rule? rule = null, bool repeat = false) =>
        HasNewFlags |= Quote.RaiseFlag(kind, line, reason, rule?.Id, RecordedAt, repeat);
}
