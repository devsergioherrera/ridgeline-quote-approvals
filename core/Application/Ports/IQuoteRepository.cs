using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Ports;

public interface IQuoteRepository
{
    Task<Quote?> FindAsync(DraftId draftId, CancellationToken cancellationToken);

    /// <summary>The latest non-duplicate quote with this fingerprint that we received before the given one.</summary>
    Task<Quote?> FindOriginalAsync(Quote quote, CancellationToken cancellationToken);

    Task<IReadOnlyList<Quote>> ListAsync(QuoteFilter filter, CancellationToken cancellationToken);

    /// <summary>Quotes whose status says a pipeline still has to run, oldest first.</summary>
    Task<IReadOnlyList<DraftId>> ListNeedingCheckAsync(CancellationToken cancellationToken);

    /// <summary>Saves the new quote in its own transaction. Returns false when the draft id already exists.</summary>
    Task<bool> TryAddAsync(Quote quote, CancellationToken cancellationToken);
}
