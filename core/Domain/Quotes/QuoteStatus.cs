namespace Ridgeline.Domain.Quotes;

public enum QuoteStatus
{
    /// <summary>Saved, waiting for the draft-received pipeline.</summary>
    Received,

    /// <summary>Waiting for a specialist.</summary>
    SpecialistReview,

    /// <summary>Signed by a specialist, waiting for the approver-required pipeline.</summary>
    NeedsApproverCheck,

    /// <summary>Waiting for the assigned manager or VP.</summary>
    AwaitingApprover,

    Approved,
    Rejected,
    Duplicate,
}
