using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Application.Ports;
using Ridgeline.Application.UseCases;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Persistence;

public sealed class EfUnitOfWork(RidgelineDbContext db) : IUnitOfWork
{
    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new StateConflictException("Someone else changed this at the same time. Load it again and retry.");
        }
    }

    public void Discard() => db.ChangeTracker.Clear();
}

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

public sealed class EfRuleRepository(RidgelineDbContext db) : IRuleRepository
{
    public async Task<IReadOnlyList<Rule>> ListAsync(CancellationToken cancellationToken) =>
        await db.Rules.Include(rule => rule.Conditions)
            .OrderBy(rule => rule.Kind).ThenBy(rule => rule.Priority)
            .ToListAsync(cancellationToken);

    public Task<Rule?> FindAsync(RuleId id, CancellationToken cancellationToken) =>
        db.Rules.Include(rule => rule.Conditions).FirstOrDefaultAsync(rule => rule.Id == id, cancellationToken);

    public void Add(Rule rule) => db.Rules.Add(rule);
}

public sealed class EfUserRepository(RidgelineDbContext db) : IUserRepository
{
    public Task<User?> FindAsync(UserId id, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().FirstOrDefaultAsync(user => user.Id == id && user.IsActive, cancellationToken);

    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().Where(user => user.IsActive).ToListAsync(cancellationToken);
}

public sealed class EfCatalogRepository(RidgelineDbContext db) : ICatalogRepository
{
    public Task<Customer?> FindCustomerAsync(CustomerId id, CancellationToken cancellationToken) =>
        db.Customers.AsNoTracking().FirstOrDefaultAsync(customer => customer.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Product>> ListProductsAsync(
        IReadOnlyCollection<PartNumber> partNumbers, CancellationToken cancellationToken) =>
        await db.Products.AsNoTracking()
            .Where(product => partNumbers.Contains(product.PartNumber))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ContractPrice>> ListContractPricesAsync(
        CustomerId customerId, CancellationToken cancellationToken) =>
        await db.ContractPrices.AsNoTracking()
            .Where(contract => contract.CustomerId == customerId)
            .ToListAsync(cancellationToken);

    public Task<DateTimeOffset?> FindLatestExportTimeAsync(CancellationToken cancellationToken) =>
        db.ErpExports
            .OrderByDescending(export => export.Id)
            .Select(export => (DateTimeOffset?)export.ExportedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task ReplaceAsync(ErpSnapshot snapshot, DateTimeOffset syncedAt, CancellationToken cancellationToken)
    {
        await MergeAsync(snapshot.Customers, customer => customer.Id, db.Customers, cancellationToken);
        await MergeAsync(snapshot.Products, product => product.PartNumber, db.Products, cancellationToken);
        await MergeAsync(snapshot.ContractPrices, contract => (contract.CustomerId, contract.PartNumber, contract.ValidFrom),
            db.ContractPrices, cancellationToken);
        await MergeUsersAsync(snapshot.Users, cancellationToken);
        db.ErpExports.Add(new ErpExport { ExportedAt = snapshot.ExportedAt, SyncedAt = syncedAt });
    }

    private async Task MergeAsync<TEntity, TKey>(
        IReadOnlyList<TEntity> incoming, Func<TEntity, TKey> keyOf, DbSet<TEntity> table, CancellationToken cancellationToken)
        where TEntity : class
        where TKey : notnull
    {
        Dictionary<TKey, TEntity> missing = await table.ToDictionaryAsync(keyOf, cancellationToken);
        foreach (TEntity entity in incoming)
        {
            if (missing.Remove(keyOf(entity), out TEntity? existing))
            {
                db.Entry(existing).CurrentValues.SetValues(entity);
            }
            else
            {
                table.Add(entity);
            }
        }

        table.RemoveRange(missing.Values);
    }

    /// <summary>Users are never deleted, because past approvals point to them.</summary>
    private async Task MergeUsersAsync(IReadOnlyList<User> incoming, CancellationToken cancellationToken)
    {
        Dictionary<UserId, User> missing = await db.Users.ToDictionaryAsync(user => user.Id, cancellationToken);
        foreach (User user in incoming)
        {
            if (missing.Remove(user.Id, out User? existing))
            {
                db.Entry(existing).CurrentValues.SetValues(user);
            }
            else
            {
                db.Users.Add(user);
            }
        }

        foreach (User user in missing.Values)
        {
            user.Deactivate();
        }
    }
}

public sealed class EfAuditLog(RidgelineDbContext db) : IAuditLog
{
    public void Add(AuditEntry entry) => db.AuditEntries.Add(entry);

    public async Task<IReadOnlyList<AuditEntry>> SearchAsync(AuditFilter filter, CancellationToken cancellationToken)
    {
        IQueryable<AuditEntry> query = db.AuditEntries.AsNoTracking();
        if (filter.EntityType is AuditEntityType entityType)
        {
            query = query.Where(entry => entry.EntityType == entityType);
        }

        if (filter.EntityKey is string entityKey)
        {
            query = query.Where(entry => entry.EntityKey == entityKey);
        }

        if (filter.ActorId is UserId actorId)
        {
            query = query.Where(entry => entry.ActorId == actorId);
        }

        if (filter.Action is AuditAction action)
        {
            query = query.Where(entry => entry.Action == action);
        }

        if (filter.From is DateTimeOffset from)
        {
            query = query.Where(entry => entry.OccurredAt >= from);
        }

        if (filter.To is DateTimeOffset to)
        {
            query = query.Where(entry => entry.OccurredAt < to);
        }

        return await query.OrderBy(entry => entry.Id).Take(filter.Limit).ToListAsync(cancellationToken);
    }
}
