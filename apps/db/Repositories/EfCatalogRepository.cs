using Microsoft.EntityFrameworkCore;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Users;

namespace Ridgeline.Persistence.Repositories;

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
