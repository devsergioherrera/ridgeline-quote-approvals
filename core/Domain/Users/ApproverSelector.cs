using Ridgeline.Domain.Common;

namespace Ridgeline.Domain.Users;

public static class ApproverSelector
{
    /// <summary>Follows the backup chain until someone is in the office. Returns null when nobody is.</summary>
    public static User? Select(UserRole role, Region? region, IReadOnlyList<User> users, DateOnly today)
    {
        User? candidate = users
            .Where(user => user.Role == role && (user.Region == Region.All || (region is Region known && user.Covers(known))))
            .OrderBy(user => user.Id.Value, StringComparer.Ordinal)
            .FirstOrDefault();

        HashSet<UserId> visited = [];
        while (candidate is not null && !candidate.IsAvailableOn(today))
        {
            visited.Add(candidate.Id);
            UserId? backupId = candidate.BackupId;
            candidate = users.FirstOrDefault(user => user.Id == backupId && !visited.Contains(user.Id));
        }

        return candidate;
    }
}
