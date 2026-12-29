using Microsoft.EntityFrameworkCore;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;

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
