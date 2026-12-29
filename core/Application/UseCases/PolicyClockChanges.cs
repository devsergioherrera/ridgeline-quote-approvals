using Ridgeline.Application.Ports;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Common;

namespace Ridgeline.Application.UseCases;

public sealed class PolicyClockService(IPolicyClock clock, IAuditLog auditLog, IUnitOfWork unitOfWork, TimeProvider time)
{
    public async Task ChangeAsync(DateTimeOffset? fixedTime, UserId userId, CancellationToken cancellationToken)
    {
        string before = Describe();
        string after = fixedTime?.ToString("O") ?? "real time";
        auditLog.Add(new AuditEntry
        {
            OccurredAt = time.GetUtcNow(),
            ActorId = userId,
            EntityType = AuditEntityType.PolicyClock,
            EntityKey = "policy_clock",
            Action = AuditAction.ClockChanged,
            Field = "now",
            ValueBefore = before,
            ValueAfter = after,
        });
        await unitOfWork.SaveAsync(cancellationToken);
        clock.Set(fixedTime);
    }

    private string Describe() => clock.IsFixed ? clock.Now.ToString("O") : "real time";
}
