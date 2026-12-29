namespace Ridgeline.Application.Ports;

/// <summary>
/// The time the approval policy believes it is: contract validity, data age, out-of-office dates.
/// Audit entries and metrics use the real time instead (<see cref="TimeProvider"/>).
/// </summary>
public interface IPolicyClock
{
    DateTimeOffset Now { get; }

    bool IsFixed { get; }

    /// <summary>Fixes the policy time. Null returns to the real time.</summary>
    void Set(DateTimeOffset? fixedTime);
}
