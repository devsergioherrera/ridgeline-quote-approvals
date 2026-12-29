using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Domain.Quotes;

public sealed class QuoteLine
{
    private QuoteLine()
    {
    }

    internal QuoteLine(DraftLine draft)
    {
        Line = draft.Line;
        PartNumber = draft.PartNumber;
        Description = draft.Description;
        Quantity = draft.Quantity;
        Unit = draft.Unit;
        ExtractionConfidence = draft.ExtractionConfidence;
    }

    public long Id { get; private set; }

    public int Line { get; private set; }

    public PartNumber PartNumber { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public int Quantity { get; private set; }

    public string Unit { get; private set; } = string.Empty;

    public decimal ExtractionConfidence { get; private set; }

    public decimal? ListPrice { get; private set; }

    public decimal? UnitPrice { get; private set; }

    public PriceSource PriceSource { get; private set; }

    public StockStatus StockStatus { get; private set; }

    public int? StockTotal { get; private set; }

    public DateTimeOffset? StockAsOf { get; private set; }

    internal void SetPrice(LinePrice price)
    {
        ListPrice = price.ListPrice;
        UnitPrice = price.UnitPrice;
        PriceSource = price.Source;
    }

    internal void SetStock(StockReading reading)
    {
        StockStatus = reading.Status;
        StockTotal = reading.Total;
        StockAsOf = reading.AsOf;
    }
}

public sealed class ReviewFlag
{
    private ReviewFlag()
    {
    }

    internal ReviewFlag(FlagKind kind, int? line, string reason, RuleId? ruleId, DateTimeOffset raisedAt)
    {
        Kind = kind;
        Line = line;
        Reason = reason;
        RuleId = ruleId;
        RaisedAt = raisedAt;
    }

    public long Id { get; private set; }

    public FlagKind Kind { get; private set; }

    /// <summary>Null when the flag is about the whole quote.</summary>
    public int? Line { get; private set; }

    public string Reason { get; private set; } = string.Empty;

    public RuleId? RuleId { get; private set; }

    public DateTimeOffset RaisedAt { get; private set; }

    public UserId? ResolvedBy { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }

    public bool IsOpen => ResolvedAt is null;

    internal void Resolve(UserId userId, DateTimeOffset at)
    {
        ResolvedBy = userId;
        ResolvedAt = at;
    }
}

public sealed class ApprovalStep
{
    private ApprovalStep()
    {
    }

    internal ApprovalStep(StepKind kind, UserId? assignedTo, RuleId? ruleId, DateTimeOffset createdAt)
    {
        Kind = kind;
        AssignedTo = assignedTo;
        RuleId = ruleId;
        CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public StepKind Kind { get; private set; }

    /// <summary>Null for the specialist step: any specialist may take it.</summary>
    public UserId? AssignedTo { get; private set; }

    public RuleId? RuleId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Decision Decision { get; private set; }

    public UserId? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public string? Note { get; private set; }

    public bool CanBeDecidedBy(User user) => Kind switch
    {
        StepKind.Specialist => user.Role == UserRole.QuoteSpecialist,
        StepKind.Approver => user.Id == AssignedTo,
        _ => false,
    };

    internal void Decide(Decision decision, UserId userId, string? note, DateTimeOffset at)
    {
        Decision = decision;
        DecidedBy = userId;
        Note = note;
        DecidedAt = at;
    }
}
