using Ridgeline.Application.Decisions;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Api.Contracts;

public sealed record BulkApprovalResponse(string DraftId, bool IsApproved, QuoteStatus? Status, string? Error)
{
    public static BulkApprovalResponse From(BulkApprovalResult result) =>
        new(result.DraftId.Value, result.IsApproved, result.Status, result.Error);
}
