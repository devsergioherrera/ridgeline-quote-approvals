using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.UseCases;

/// <summary>Only saves drafts. Validation happens later, driven by the quote status.</summary>
public sealed class DraftIntakeService(IQuoteRepository quotes, ICheckSignal signal, TimeProvider time)
{
    public async Task<ReceiveResult> ReceiveAsync(QuoteDraft draft, UserId? receivedFrom, CancellationToken cancellationToken)
    {
        Quote quote;
        try
        {
            quote = new Quote(draft, receivedFrom, time.GetUtcNow());
        }
        catch (InvalidInputException exception)
        {
            return new ReceiveResult(draft.DraftId, ReceiveOutcome.Invalid, null, exception.Message);
        }

        if (await quotes.TryAddAsync(quote, cancellationToken))
        {
            signal.Notify();
            return new ReceiveResult(draft.DraftId, ReceiveOutcome.Created, quote.Status, null);
        }

        Quote existing = await quotes.FindAsync(draft.DraftId, cancellationToken)
            ?? throw new EntityNotFoundException($"{draft.DraftId} was not found.");
        return existing.IsSameContentAs(draft)
            ? new ReceiveResult(draft.DraftId, ReceiveOutcome.AlreadyReceived, existing.Status, null)
            : new ReceiveResult(draft.DraftId, ReceiveOutcome.Conflict, existing.Status,
                $"{draft.DraftId} was already received with different content.");
    }

    /// <summary>One transaction per draft, so a bad draft never loses the good ones.</summary>
    public async Task<IReadOnlyList<ReceiveResult>> ReceiveManyAsync(
        IReadOnlyList<QuoteDraft> drafts, UserId? receivedFrom, CancellationToken cancellationToken)
    {
        List<ReceiveResult> results = [];
        foreach (QuoteDraft draft in drafts)
        {
            results.Add(await ReceiveAsync(draft, receivedFrom, cancellationToken));
        }

        return results;
    }
}

public enum ReceiveOutcome
{
    Created,

    /// <summary>The same draft was sent again. Nothing changed.</summary>
    AlreadyReceived,

    /// <summary>The draft id exists with different content.</summary>
    Conflict,

    Invalid,
}

public sealed record ReceiveResult(DraftId DraftId, ReceiveOutcome Outcome, QuoteStatus? Status, string? Error);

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

public sealed record DraftLinePayload(
    int Line, string PartNumber, string Description, int Quantity, string Unit, decimal ExtractionConfidence)
{
    public DraftLine ToDraftLine() =>
        new(Line, new PartNumber(PartNumber.Trim()), Description, Quantity, Unit, ExtractionConfidence);
}
