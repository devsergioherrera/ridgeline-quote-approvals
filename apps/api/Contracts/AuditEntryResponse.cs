using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Api.Contracts;

public sealed record AuditEntryResponse(
    long Id,
    DateTimeOffset OccurredAt,
    string Actor,
    AuditEntityType EntityType,
    string EntityKey,
    AuditAction Action,
    QuoteStatus? StatusBefore,
    QuoteStatus? StatusAfter,
    string? Field,
    string? ValueBefore,
    string? ValueAfter,
    string? Detail)
{
    public static AuditEntryResponse From(AuditEntry entry) => new(
        entry.Id, entry.OccurredAt, entry.ActorId?.Value ?? "system", entry.EntityType, entry.EntityKey, entry.Action,
        entry.StatusBefore, entry.StatusAfter, entry.Field, entry.ValueBefore, entry.ValueAfter, entry.Detail);
}
