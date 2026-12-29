using Ridgeline.Application.Ports;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Common;

namespace Ridgeline.Application.UseCases;

public sealed class ErpSyncService(
    IErpGateway erp, ICatalogRepository catalog, IAuditLog auditLog, IUnitOfWork unitOfWork, TimeProvider time)
{
    /// <summary>Copies the export into our database. Returns false when this export was already copied.</summary>
    public async Task<bool> SyncAsync(UserId? requestedBy, CancellationToken cancellationToken)
    {
        ErpSnapshot snapshot = await erp.ReadSnapshotAsync(cancellationToken);
        if (await catalog.FindLatestExportTimeAsync(cancellationToken) == snapshot.ExportedAt)
        {
            return false;
        }

        DateTimeOffset now = time.GetUtcNow();
        await catalog.ReplaceAsync(snapshot, now, cancellationToken);
        auditLog.Add(new AuditEntry
        {
            OccurredAt = now,
            ActorId = requestedBy,
            EntityType = AuditEntityType.ErpExport,
            EntityKey = snapshot.ExportedAt.ToString("O"),
            Action = AuditAction.ErpSynced,
            Detail = $"{snapshot.Customers.Count} customers, {snapshot.Products.Count} products, "
                + $"{snapshot.ContractPrices.Count} contract prices, {snapshot.Users.Count} users",
        });
        await unitOfWork.SaveAsync(cancellationToken);
        return true;
    }
}
