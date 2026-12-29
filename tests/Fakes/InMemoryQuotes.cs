using Ridgeline.Application.Metrics;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Tests.Fakes;

public sealed class InMemoryQuotes : IQuoteRepository, IQuoteTimingReader
{
    private readonly List<Quote> _quotes = [];

    public int Count => _quotes.Count;

    public Task<Quote?> FindAsync(DraftId draftId, CancellationToken cancellationToken) =>
        Task.FromResult(_quotes.Find(quote => quote.DraftId == draftId));

    public Task<Quote?> FindOriginalAsync(Quote quote, CancellationToken cancellationToken) =>
        Task.FromResult(_quotes
            .TakeWhile(other => other.Id != quote.Id)
            .LastOrDefault(other => other.Fingerprint == quote.Fingerprint && other.Status != QuoteStatus.Duplicate));

    public Task<IReadOnlyList<Quote>> ListAsync(QuoteFilter filter, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Quote>>(_quotes.FindAll(quote =>
            (filter.Status is null || quote.Status == filter.Status)
            && (filter.ApproverId is null || quote.ApproverId == filter.ApproverId)));

    public Task<IReadOnlyList<DraftId>> ListNeedingCheckAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DraftId>>([.. _quotes
            .Where(quote => quote.Status is QuoteStatus.Received or QuoteStatus.NeedsApproverCheck)
            .Select(quote => quote.DraftId)]);

    public Task<bool> TryAddAsync(Quote quote, CancellationToken cancellationToken)
    {
        bool isNew = !_quotes.Exists(existing => existing.DraftId == quote.DraftId);
        if (isNew)
        {
            _quotes.Add(quote);
        }

        return Task.FromResult(isNew);
    }

    public Task<IReadOnlyList<QuoteTiming>> ListAsync(
        DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<QuoteTiming>>([.. _quotes.Select(quote =>
            new QuoteTiming(quote.Status, quote.RequiredRole, quote.ReceivedAt, quote.CompletedAt))]);
}
