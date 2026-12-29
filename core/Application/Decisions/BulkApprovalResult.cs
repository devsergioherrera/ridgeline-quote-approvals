using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Decisions;

public sealed record BulkApprovalResult(DraftId DraftId, bool IsApproved, QuoteStatus? Status, string? Error);
