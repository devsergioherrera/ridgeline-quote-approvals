using Ridgeline.Application.Ports;

namespace Ridgeline.Integrations.Time;

public sealed class PolicyClock(PolicyClockOptions options, TimeProvider time) : IPolicyClock
{
    private readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.TimeZone);
    private readonly Lock _lock = new();
    private DateTimeOffset? _fixedTime = options.FixedTime;

    /// <summary>Always in the policy time zone, because "valid today" depends on it.</summary>
    public DateTimeOffset Now => TimeZoneInfo.ConvertTime(ReadFixedTime() ?? time.GetUtcNow(), _timeZone);

    public bool IsFixed => ReadFixedTime().HasValue;

    public void Set(DateTimeOffset? fixedTime)
    {
        lock (_lock)
        {
            _fixedTime = fixedTime;
        }
    }

    private DateTimeOffset? ReadFixedTime()
    {
        lock (_lock)
        {
            return _fixedTime;
        }
    }
}
