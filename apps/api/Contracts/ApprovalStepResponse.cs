using Ridgeline.Domain.Quotes;

namespace Ridgeline.Api.Contracts;

public sealed record ApprovalStepResponse(
    StepKind Kind, string? AssignedTo, Decision Decision, string? DecidedBy, DateTimeOffset? DecidedAt, string? Note)
{
    public static ApprovalStepResponse From(ApprovalStep step) =>
        new(step.Kind, step.AssignedTo?.Value, step.Decision, step.DecidedBy?.Value, step.DecidedAt, step.Note);
}
