using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Application.Metrics;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Users;

namespace Ridgeline.Persistence.Repositories;

public sealed class EfQuoteRepository(RidgelineDbContext db) : IQuoteRepository, IQuoteTimingReader
{
    // https://www.sqlite.org/rescode.html#constraint_unique
    private const int UniqueConstraintViolated = 2067;

    public Task<Quote?> FindAsync(DraftId draftId, CancellationToken cancellationToken) =>
        WithDetails().FirstOrDefaultAsync(quote => quote.DraftId == draftId, cancellationToken);

    public Task<Quote?> FindOriginalAsync(Quote quote, CancellationToken cancellationToken) =>
        db.Quotes
            .Where(other => other.Fingerprint == quote.Fingerprint
                && other.Id != quote.Id
                && other.Status != QuoteStatus.Duplicate
                && other.ReceivedAt < quote.ReceivedAt)
            .OrderByDescending(other => other.ReceivedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Quote>> ListAsync(QuoteFilter filter, CancellationToken cancellationToken)
    {
        IQueryable<Quote> query = WithDetails().AsNoTracking();
        if (filter.Status is QuoteStatus status)
        {
            query = query.Where(quote => quote.Status == status);
        }

        if (filter.ApproverId is UserId approverId)
        {
            query = query.Where(quote => quote.ApproverId == approverId);
        }

        return await query.OrderBy(quote => quote.ReceivedAt).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DraftId>> ListNeedingCheckAsync(CancellationToken cancellationToken) =>
        await db.Quotes
            .Where(quote => quote.Status == QuoteStatus.Received || quote.Status == QuoteStatus.NeedsApproverCheck)
            .OrderBy(quote => quote.ReceivedAt)
            .Select(quote => quote.DraftId)
            .ToListAsync(cancellationToken);

    public async Task<bool> TryAddAsync(Quote quote, CancellationToken cancellationToken)
    {
        DraftId draftId = quote.DraftId;
        if (await db.Quotes.AnyAsync(existing => existing.DraftId == draftId, cancellationToken))
        {
            return false;
        }

        db.Quotes.Add(quote);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqliteException { SqliteExtendedErrorCode: UniqueConstraintViolated })
        {
            // Another request saved the same draft between the check and the insert.
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<IReadOnlyList<QuoteTiming>> ListAsync(
        DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken)
    {
        IQueryable<Quote> query = db.Quotes.AsNoTracking();
        if (from is DateTimeOffset start)
        {
            query = query.Where(quote => quote.ReceivedAt >= start);
        }

        if (to is DateTimeOffset end)
        {
            query = query.Where(quote => quote.ReceivedAt < end);
        }

        return await query
            .Select(quote => new QuoteTiming(quote.Status, quote.RequiredRole, quote.ReceivedAt, quote.CompletedAt))
            .ToListAsync(cancellationToken);
    }

    private IQueryable<Quote> WithDetails() =>
        db.Quotes
            .Include(quote => quote.Lines.OrderBy(line => line.Line))
            .Include(quote => quote.Flags.OrderBy(flag => flag.Id))
            .Include(quote => quote.Steps.OrderBy(step => step.Id))
            .AsSplitQuery();
}
