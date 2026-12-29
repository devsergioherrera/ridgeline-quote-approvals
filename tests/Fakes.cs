using Ridgeline.Application.Ports;
using Ridgeline.Application.UseCases;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Tests;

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

public sealed class InMemoryRules : IRuleRepository
{
    private readonly List<Rule> _rules = [.. DefaultRules.Create()];

    public Task<IReadOnlyList<Rule>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Rule>>(_rules);

    public Task<Rule?> FindAsync(RuleId id, CancellationToken cancellationToken) =>
        Task.FromResult(_rules.Find(rule => rule.Id == id));

    public void Add(Rule rule) => _rules.Add(rule);
}

public sealed class InMemoryCatalog : ICatalogRepository
{
    public List<Customer> Customers { get; } = [];

    public List<Product> Products { get; } = [];

    public List<ContractPrice> Contracts { get; } = [];

    public DateTimeOffset? ExportedAt { get; set; }

    public Task<Customer?> FindCustomerAsync(CustomerId id, CancellationToken cancellationToken) =>
        Task.FromResult(Customers.Find(customer => customer.Id == id));

    public Task<IReadOnlyList<Product>> ListProductsAsync(
        IReadOnlyCollection<PartNumber> partNumbers, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Product>>(Products.FindAll(product => partNumbers.Contains(product.PartNumber)));

    public Task<IReadOnlyList<ContractPrice>> ListContractPricesAsync(
        CustomerId customerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ContractPrice>>(Contracts.FindAll(contract => contract.CustomerId == customerId));

    public Task<DateTimeOffset?> FindLatestExportTimeAsync(CancellationToken cancellationToken) =>
        Task.FromResult(ExportedAt);

    public Task ReplaceAsync(ErpSnapshot snapshot, DateTimeOffset syncedAt, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The ERP copy is prepared by the test itself.");
}

public sealed class InMemoryUsers(IReadOnlyList<User> users) : IUserRepository
{
    public Task<User?> FindAsync(UserId id, CancellationToken cancellationToken) =>
        Task.FromResult(users.FirstOrDefault(user => user.Id == id));

    public Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken) => Task.FromResult(users);
}

public sealed class FakeStock : IStockGateway
{
    public Dictionary<PartNumber, StockReading> Readings { get; } = [];

    public bool IsDown { get; set; }

    public Task<IReadOnlyDictionary<PartNumber, StockReading>> ReadAsync(
        IReadOnlyCollection<PartNumber> partNumbers, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<PartNumber, StockReading>>(partNumbers.ToDictionary(
            part => part,
            part => IsDown ? StockReading.Unavailable : Readings.GetValueOrDefault(part, StockReading.NotFound)));
}

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public void Discard()
    {
    }
}

public sealed class FakeSignal : ICheckSignal
{
    public void Notify()
    {
    }
}

public sealed class FakePolicyClock(DateTimeOffset now) : IPolicyClock
{
    public DateTimeOffset Now { get; private set; } = now;

    public bool IsFixed => true;

    public void Set(DateTimeOffset? fixedTime) => Now = fixedTime ?? Now;
}

public sealed class ManualTime(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan duration) => _now += duration;
}
