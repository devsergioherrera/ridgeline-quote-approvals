using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;

namespace Ridgeline.Application.Ports;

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
