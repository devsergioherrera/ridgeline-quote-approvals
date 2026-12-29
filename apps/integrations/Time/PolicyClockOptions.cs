namespace Ridgeline.Integrations.Time;

public sealed class PolicyClockOptions
{
    /// <summary>Policy time at startup. Leave it empty to use the real time.</summary>
    public DateTimeOffset? FixedTime { get; init; }

    public string TimeZone { get; init; } = "America/Chicago";

    /// <summary>Lets the API change the policy time. Must be off in production.</summary>
    public bool AllowChanges { get; init; }
}
