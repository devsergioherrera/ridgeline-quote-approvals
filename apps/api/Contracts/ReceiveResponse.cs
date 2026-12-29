using Ridgeline.Application.Intake;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Api.Contracts;

public sealed record ReceiveResponse(string DraftId, ReceiveOutcome Outcome, QuoteStatus? Status, string? Error)
{
    public static ReceiveResponse From(ReceiveResult result) =>
        new(result.DraftId.Value, result.Outcome, result.Status, result.Error);
}
