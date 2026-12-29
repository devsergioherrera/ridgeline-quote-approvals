namespace Ridgeline.Domain.Quotes;

/// <summary>The only status changes that can happen. Everything else is refused.</summary>
public static class QuoteTransitions
{
    public static bool IsAllowed(QuoteStatus from, QuoteStatus to) => (from, to) switch
    {
        (QuoteStatus.Received, QuoteStatus.Duplicate or QuoteStatus.SpecialistReview) => true,
        (QuoteStatus.SpecialistReview, QuoteStatus.NeedsApproverCheck or QuoteStatus.Approved or QuoteStatus.Rejected) => true,
        (QuoteStatus.NeedsApproverCheck, QuoteStatus.AwaitingApprover or QuoteStatus.SpecialistReview) => true,
        (QuoteStatus.AwaitingApprover, QuoteStatus.Approved or QuoteStatus.Rejected) => true,
        _ => false,
    };
}
