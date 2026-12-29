using Ridgeline.Application.UseCases;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Api;

public sealed record QuoteResponse(
    Guid Id,
    string DraftId,
    string RfqId,
    string CustomerId,
    QuoteStatus Status,
    decimal ProposedDiscountPct,
    decimal? ListTotal,
    decimal? NetTotal,
    decimal? EffectiveDiscountPct,
    UserRole? RequiredRole,
    string? ApproverId,
    string? DuplicateOf,
    DateTimeOffset ReceivedAt,
    DateTimeOffset? CompletedAt,
    IReadOnlyList<QuoteLineResponse> Lines,
    IReadOnlyList<ReviewFlagResponse> Flags,
    IReadOnlyList<ApprovalStepResponse> Steps)
{
    public static QuoteResponse From(Quote quote) => new(
        quote.Id,
        quote.DraftId.Value,
        quote.RfqId,
        quote.CustomerId.Value,
        quote.Status,
        quote.ProposedDiscountPct,
        Round(quote.ListTotal),
        Round(quote.NetTotal),
        Round(quote.EffectiveDiscountPct),
        quote.RequiredRole,
        quote.ApproverId?.Value,
        quote.DuplicateOf?.Value,
        quote.ReceivedAt,
        quote.CompletedAt,
        [.. quote.Lines.Select(QuoteLineResponse.From)],
        [.. quote.Flags.Select(ReviewFlagResponse.From)],
        [.. quote.Steps.Select(ApprovalStepResponse.From)]);

    private static decimal? Round(decimal? value) =>
        value is decimal known ? decimal.Round(known, 2, MidpointRounding.AwayFromZero) : null;
}

public sealed record QuoteLineResponse(
    int Line,
    string PartNumber,
    string Description,
    int Quantity,
    decimal ExtractionConfidence,
    decimal? ListPrice,
    decimal? UnitPrice,
    PriceSource PriceSource,
    StockStatus StockStatus,
    int? StockTotal,
    DateTimeOffset? StockAsOf)
{
    public static QuoteLineResponse From(QuoteLine line) => new(
        line.Line, line.PartNumber.Value, line.Description, line.Quantity, line.ExtractionConfidence, line.ListPrice,
        line.UnitPrice, line.PriceSource, line.StockStatus, line.StockTotal, line.StockAsOf);
}

public sealed record ReviewFlagResponse(long Id, FlagKind Kind, int? Line, string Reason, bool IsOpen, string? ResolvedBy)
{
    public static ReviewFlagResponse From(ReviewFlag flag) =>
        new(flag.Id, flag.Kind, flag.Line, flag.Reason, flag.IsOpen, flag.ResolvedBy?.Value);
}

public sealed record ApprovalStepResponse(
    StepKind Kind, string? AssignedTo, Decision Decision, string? DecidedBy, DateTimeOffset? DecidedAt, string? Note)
{
    public static ApprovalStepResponse From(ApprovalStep step) =>
        new(step.Kind, step.AssignedTo?.Value, step.Decision, step.DecidedBy?.Value, step.DecidedAt, step.Note);
}

public sealed record ReceiveResponse(string DraftId, ReceiveOutcome Outcome, QuoteStatus? Status, string? Error)
{
    public static ReceiveResponse From(ReceiveResult result) =>
        new(result.DraftId.Value, result.Outcome, result.Status, result.Error);
}

/// <param name="AcknowledgedFlagIds">Ids of the open flags the specialist has reviewed and accepts.</param>
public sealed record ApproveRequest(string? Note = null, IReadOnlyList<long>? AcknowledgedFlagIds = null);

public sealed record RejectRequest(string Reason);

public sealed record BulkApproveRequest(IReadOnlyList<string> DraftIds, string? Note = null);

public sealed record BulkApprovalResponse(string DraftId, bool IsApproved, QuoteStatus? Status, string? Error)
{
    public static BulkApprovalResponse From(BulkApprovalResult result) =>
        new(result.DraftId.Value, result.IsApproved, result.Status, result.Error);
}

public sealed record RuleConditionContract(Metric Metric, ComparisonOperator Comparison, decimal Value);

public sealed record RuleRequest(
    string Name,
    RuleKind Kind,
    int Priority,
    UserRole? RequiredRole,
    FlagKind? FlagKind,
    bool IsActive,
    IReadOnlyList<RuleConditionContract> Conditions)
{
    public RuleDefinition ToDefinition() => new(
        Name, Kind, Priority, RequiredRole, FlagKind, IsActive,
        [.. Conditions.Select(condition => new RuleCondition(condition.Metric, condition.Comparison, condition.Value))]);
}

public sealed record RuleResponse(
    int Id,
    string Name,
    RuleKind Kind,
    int Priority,
    UserRole? RequiredRole,
    FlagKind? FlagKind,
    bool IsActive,
    IReadOnlyList<RuleConditionContract> Conditions)
{
    public static RuleResponse From(Rule rule) => new(
        rule.Id.Value, rule.Name, rule.Kind, rule.Priority, rule.RequiredRole, rule.FlagKind, rule.IsActive,
        [.. rule.Conditions.Select(condition =>
            new RuleConditionContract(condition.Metric, condition.Comparison, condition.Value))]);
}

public sealed record AuditEntryResponse(
    long Id,
    DateTimeOffset OccurredAt,
    string Actor,
    AuditEntityType EntityType,
    string EntityKey,
    AuditAction Action,
    QuoteStatus? StatusBefore,
    QuoteStatus? StatusAfter,
    string? Field,
    string? ValueBefore,
    string? ValueAfter,
    string? Detail)
{
    public static AuditEntryResponse From(AuditEntry entry) => new(
        entry.Id, entry.OccurredAt, entry.ActorId?.Value ?? "system", entry.EntityType, entry.EntityKey, entry.Action,
        entry.StatusBefore, entry.StatusAfter, entry.Field, entry.ValueBefore, entry.ValueAfter, entry.Detail);
}

/// <param name="FixedTime">The policy time to use, or null to return to the real time.</param>
public sealed record ChangeClockRequest(DateTimeOffset? FixedTime);

public sealed record ClockResponse(DateTimeOffset PolicyTime, bool IsFixed, DateTimeOffset RealTime);

public sealed record ErpSyncResponse(bool IsNewExport);
