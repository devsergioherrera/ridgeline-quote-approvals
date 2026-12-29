using Ridgeline.Application.Pipelines.Steps;
using Ridgeline.Domain.Quotes;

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
