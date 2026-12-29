using Ridgeline.Domain.Common;
using Ridgeline.Domain.Users;

namespace Ridgeline.Application.Ports;

public interface IUserRepository
{
    Task<User?> FindAsync(UserId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken);
}
