using Ridgeline.Domain.Common;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Domain.Quotes;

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
