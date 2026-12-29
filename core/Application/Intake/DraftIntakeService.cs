using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Intake;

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
