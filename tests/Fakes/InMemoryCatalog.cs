using Ridgeline.Application.Ports;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;

namespace Ridgeline.Tests.Fakes;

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
