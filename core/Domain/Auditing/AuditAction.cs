namespace Ridgeline.Domain.Auditing;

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
