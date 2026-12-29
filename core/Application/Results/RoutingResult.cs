namespace Ridgeline.Application.Results;

public sealed record RoutingResult(
    string DraftId,
    RoutingStatus Status,
    decimal? NetTotal,
    decimal? EffectiveDiscountPct,
    string? ApproverId,
    IReadOnlyList<RoutingFlag> SpecialistReviewFlags,
    string? DuplicateOf);
