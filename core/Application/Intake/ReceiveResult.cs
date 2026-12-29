using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Intake;

public sealed record ReceiveResult(DraftId DraftId, ReceiveOutcome Outcome, QuoteStatus? Status, string? Error);
