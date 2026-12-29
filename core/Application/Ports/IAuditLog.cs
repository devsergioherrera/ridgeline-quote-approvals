using Ridgeline.Domain.Auditing;

namespace Ridgeline.Application.Ports;

public interface IAuditLog
{
    void Add(AuditEntry entry);

    Task<IReadOnlyList<AuditEntry>> SearchAsync(AuditFilter filter, CancellationToken cancellationToken);
}
