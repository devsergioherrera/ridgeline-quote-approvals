using Microsoft.EntityFrameworkCore;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Users;

namespace Ridgeline.Persistence.Repositories;

public sealed class EfUserRepository(RidgelineDbContext db) : IUserRepository
{
    public Task<User?> FindAsync(UserId id, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().FirstOrDefaultAsync(user => user.Id == id && user.IsActive, cancellationToken);

    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().Where(user => user.IsActive).ToListAsync(cancellationToken);
}
