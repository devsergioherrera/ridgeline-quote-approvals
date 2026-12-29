using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Domain.Auditing;

/// <summary>Who did what, when, and the values before and after. Never updated or deleted.</summary>
public sealed class AuditEntry
{
    public long Id { get; private init; }

    public required DateTimeOffset OccurredAt { get; init; }

    /// <summary>Null when the system acted by itself.</summary>
    public required UserId? ActorId { get; init; }

    public required AuditEntityType EntityType { get; init; }

    /// <summary>The draft id, rule id or other key a person would search for.</summary>
    public required string EntityKey { get; init; }

    public required AuditAction Action { get; init; }

    public QuoteStatus? StatusBefore { get; init; }

    public QuoteStatus? StatusAfter { get; init; }

    public string? Field { get; init; }

    public string? ValueBefore { get; init; }

    public string? ValueAfter { get; init; }

    public string? Detail { get; init; }
}

public enum AuditAction
{
    DraftReceived,
    DuplicateDetected,
    Priced,
    StockChecked,
    FlagRaised,
    FlagResolved,
    RouteDecided,
    SentToSpecialist,
    SpecialistApproved,
    ReturnedToSpecialist,
    ApproverAssigned,
    Approved,
    Rejected,
    RuleCreated,
    RuleChanged,
    ErpSynced,
    ClockChanged,
}

public enum AuditEntityType
{
    Quote,
    Rule,
    ErpExport,
    PolicyClock,
}
