using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Intake;

/// <summary>A draft as the extraction team sends it, by API or by file.</summary>
public sealed record DraftPayload(
    string DraftId,
    string RfqId,
    string CustomerId,
    DateTimeOffset CreatedAt,
    string PreparedBy,
    decimal ProposedDiscountPct,
    IReadOnlyList<DraftLinePayload> Lines,
    string? Note = null)
{
    public QuoteDraft ToDraft() => new(
        new DraftId(DraftId.Trim()), RfqId.Trim(), new CustomerId(CustomerId.Trim()), CreatedAt, new UserId(PreparedBy.Trim()),
        ProposedDiscountPct, [.. Lines.Select(line => line.ToDraftLine())]);
}
