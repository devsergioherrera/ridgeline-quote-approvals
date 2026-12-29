using Ridgeline.Domain.Common;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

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

public enum StepKind
{
    Specialist,
    Approver,
}

public enum Decision
{
    Pending,
    Approved,
    Rejected,
}

public enum FlagKind
{
    LowConfidence,
    ExpiredContract,
    UnknownProduct,
    DiscontinuedProduct,
    UnknownCustomer,
    PartNotInStockApi,
    OutOfStock,
    InsufficientStock,
    StaleStock,
    StockUnavailable,
    StalePricing,
    PriceChanged,
    NoApproverAvailable,
}

public enum StockStatus
{
    NotChecked,
    Found,
    NotFound,
    Unavailable,
}

public sealed record StockReading(StockStatus Status, int? Total, DateTimeOffset? AsOf)
{
    public static readonly StockReading NotFound = new(StockStatus.NotFound, null, null);
    public static readonly StockReading Unavailable = new(StockStatus.Unavailable, null, null);

    public static StockReading Found(int total, DateTimeOffset asOf) => new(StockStatus.Found, total, asOf);
}

public sealed record ApprovalRoute(UserRole? RequiredRole, UserId? ApproverId, RuleId? RuleId, string Explanation);
