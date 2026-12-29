using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Users;

namespace Ridgeline.Api.Contracts;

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
