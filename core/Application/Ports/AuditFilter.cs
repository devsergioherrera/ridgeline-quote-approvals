using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Common;

namespace Ridgeline.Application.Ports;

public sealed record AuditFilter(
    AuditEntityType? EntityType,
    string? EntityKey,
    UserId? ActorId,
    AuditAction? Action,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Limit);
