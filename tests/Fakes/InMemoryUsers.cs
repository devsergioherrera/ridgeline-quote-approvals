using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Users;

namespace Ridgeline.Tests.Fakes;

public sealed class InMemoryUsers(IReadOnlyList<User> users) : IUserRepository
{
    public Task<User?> FindAsync(UserId id, CancellationToken cancellationToken) =>
        Task.FromResult(users.FirstOrDefault(user => user.Id == id));

    public Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken) => Task.FromResult(users);
}
