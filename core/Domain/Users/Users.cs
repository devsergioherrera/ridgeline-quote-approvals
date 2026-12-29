using Ridgeline.Domain.Common;

namespace Ridgeline.Domain.Users;

public enum UserRole
{
    QuoteSpecialist,
    RegionalManager,
    SalesOperationsDirector,
    VpSales,
}

public enum Region
{
    West,
    Central,
    East,
    All,
}

public sealed class User
{
    private User()
    {
    }

    public User(
        UserId id, string name, UserRole role, Region region, UserId? backupId, DateOnly? outOfOfficeFrom, DateOnly? outOfOfficeTo)
    {
        Id = id;
        Name = name;
        Role = role;
        Region = region;
        BackupId = backupId;
        OutOfOfficeFrom = outOfOfficeFrom;
        OutOfOfficeTo = outOfOfficeTo;
    }

    public UserId Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public Region Region { get; private set; }

    public UserId? BackupId { get; private set; }

    public DateOnly? OutOfOfficeFrom { get; private set; }

    public DateOnly? OutOfOfficeTo { get; private set; }

    /// <summary>False when the ERP export no longer lists the user. Kept so old approvals still show who made them.</summary>
    public bool IsActive { get; private set; } = true;

    public void Deactivate() => IsActive = false;

    public bool IsAvailableOn(DateOnly date) =>
        OutOfOfficeFrom is not DateOnly from || date < from || (OutOfOfficeTo is DateOnly to && date > to);

    public bool Covers(Region region) => Region == Region.All || Region == region;
}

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
