using Ridgeline.Application.Pipelines.Steps;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Pipelines;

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
