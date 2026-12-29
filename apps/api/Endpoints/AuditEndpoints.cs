using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Ridgeline.Api.Contracts;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Common;

namespace Ridgeline.Api.Endpoints;

public static class AuditEndpoints
{
    private const int DefaultLimit = 200;
    private const int MaxLimit = 1_000;

    public static void MapAuditEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/audit", SearchAsync).WithTags("Audit")
            .WithSummary("Search who did what, and when. Use entity_key for a draft id.");

    private static async Task<Ok<IReadOnlyList<AuditEntryResponse>>> SearchAsync(
        [FromQuery(Name = "entity_type")] AuditEntityType? entityType, [FromQuery(Name = "entity_key")] string? entityKey,
        [FromQuery(Name = "actor_id")] string? actorId, AuditAction? action,
        DateTimeOffset? from, DateTimeOffset? to, int? limit, IAuditLog auditLog, CancellationToken cancellationToken)
    {
        AuditFilter filter = new(entityType, entityKey, actorId is null ? null : new UserId(actorId), action, from, to,
            Math.Clamp(limit ?? DefaultLimit, 1, MaxLimit));
        IReadOnlyList<AuditEntry> entries = await auditLog.SearchAsync(filter, cancellationToken);
        return TypedResults.Ok<IReadOnlyList<AuditEntryResponse>>([.. entries.Select(AuditEntryResponse.From)]);
    }
}
