using Microsoft.EntityFrameworkCore;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Common;

namespace Ridgeline.Persistence.Repositories;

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
