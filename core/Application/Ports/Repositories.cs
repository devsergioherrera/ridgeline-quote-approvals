using Ridgeline.Application.UseCases;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Application.Ports;

public interface IUnitOfWork
{
    /// <summary>Saves everything pending in one transaction. Throws StateConflictException when someone else saved first.</summary>
    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>Forgets unsaved changes, so one failed quote cannot affect the next one.</summary>
    void Discard();
}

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

public sealed record QuoteFilter(QuoteStatus? Status, UserId? ApproverId);

public interface IQuoteTimingReader
{
    Task<IReadOnlyList<QuoteTiming>> ListAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken);
}

public interface IRuleRepository
{
    Task<IReadOnlyList<Rule>> ListAsync(CancellationToken cancellationToken);

    Task<Rule?> FindAsync(RuleId id, CancellationToken cancellationToken);

    void Add(Rule rule);
}

public interface IUserRepository
{
    Task<User?> FindAsync(UserId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken);
}

/// <summary>Our own copy of the ERP data. Pipelines read this and never the ERP.</summary>
public interface ICatalogRepository
{
    Task<Customer?> FindCustomerAsync(CustomerId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Product>> ListProductsAsync(
        IReadOnlyCollection<PartNumber> partNumbers, CancellationToken cancellationToken);

    Task<IReadOnlyList<ContractPrice>> ListContractPricesAsync(CustomerId customerId, CancellationToken cancellationToken);

    Task<DateTimeOffset?> FindLatestExportTimeAsync(CancellationToken cancellationToken);

    /// <summary>Replaces the local copy with the snapshot. Saved by the unit of work.</summary>
    Task ReplaceAsync(ErpSnapshot snapshot, DateTimeOffset syncedAt, CancellationToken cancellationToken);
}

public interface IAuditLog
{
    void Add(AuditEntry entry);

    Task<IReadOnlyList<AuditEntry>> SearchAsync(AuditFilter filter, CancellationToken cancellationToken);
}

public sealed record AuditFilter(
    AuditEntityType? EntityType,
    string? EntityKey,
    UserId? ActorId,
    AuditAction? Action,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Limit);
