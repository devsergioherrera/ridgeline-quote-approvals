using Ridgeline.Application.Ports;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.UseCases;

public sealed class RoutingResultExporter(IDraftSource source, IQuoteRepository quotes, IRoutingResultWriter writer)
{
    /// <summary>Writes the sample results in file order, once every sample draft has been validated.</summary>
    public async Task<bool> ExportAsync(CancellationToken cancellationToken)
    {
        List<RoutingResult> results = [];
        foreach (QuoteDraft draft in await source.ReadAllAsync(cancellationToken))
        {
            Quote? quote = await quotes.FindAsync(draft.DraftId, cancellationToken);
            if (quote is null || quote.Status == QuoteStatus.Received)
            {
                return false;
            }

            results.Add(ToResult(quote));
        }

        await writer.WriteAsync(results, cancellationToken);
        return true;
    }

    private static RoutingResult ToResult(Quote quote) => new(
        quote.DraftId.Value,
        quote.DuplicateOf is not null ? RoutingStatus.Duplicate
            : quote.RequiredRole is not null ? RoutingStatus.ApproverRequired
            : RoutingStatus.SpecialistOnly,
        Round(quote.NetTotal),
        Round(quote.EffectiveDiscountPct),
        quote.ApproverId?.Value,
        [.. quote.Flags.OrderBy(flag => flag.Line ?? 0).Select(flag => new RoutingFlag(flag.Line, flag.Reason))],
        quote.DuplicateOf?.Value);

    private static decimal? Round(decimal? value) =>
        value is decimal known ? decimal.Round(known, 2, MidpointRounding.AwayFromZero) : null;
}

public sealed record RoutingResult(
    string DraftId,
    RoutingStatus Status,
    decimal? NetTotal,
    decimal? EffectiveDiscountPct,
    string? ApproverId,
    IReadOnlyList<RoutingFlag> SpecialistReviewFlags,
    string? DuplicateOf);

public sealed record RoutingFlag(int? Line, string Reason);

public enum RoutingStatus
{
    SpecialistOnly,
    ApproverRequired,
    Duplicate,
}
