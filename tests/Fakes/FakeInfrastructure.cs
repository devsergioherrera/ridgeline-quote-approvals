using Ridgeline.Application.Ports;

namespace Ridgeline.Tests.Fakes;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public void Discard()
    {
    }
}

public sealed class FakeSignal : ICheckSignal
{
    public void Notify()
    {
    }
}

public sealed class FakePolicyClock(DateTimeOffset now) : IPolicyClock
{
    public DateTimeOffset Now { get; private set; } = now;

    public bool IsFixed => true;

    public void Set(DateTimeOffset? fixedTime) => Now = fixedTime ?? Now;
}

public sealed class ManualTime(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan duration) => _now += duration;
}
