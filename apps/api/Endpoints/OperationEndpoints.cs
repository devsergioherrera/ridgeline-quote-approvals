using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Ridgeline.Api.Auth;
using Ridgeline.Api.Contracts;
using Ridgeline.Application.Clock;
using Ridgeline.Application.Erp;
using Ridgeline.Application.Metrics;
using Ridgeline.Application.Ports;
using Ridgeline.Integrations.Time;

namespace Ridgeline.Api.Endpoints;

public static class OperationEndpoints
{
    public static void MapOperationEndpoints(this IEndpointRouteBuilder routes, PolicyClockOptions clockOptions)
    {
        routes.MapGet("/metrics/quotes", ReadMetricsAsync).WithTags("Metrics")
            .WithSummary("Quotes received, and mean time from received to approved.");
        routes.MapPost("/erp/sync", SyncErpAsync).WithTags("ERP")
            .WithSummary("Copy the latest ERP export into our database.");
        routes.MapGet("/clock", ReadClock).WithTags("Clock").WithSummary("See the policy time and the real time.");
        if (clockOptions.AllowChanges)
        {
            routes.MapPut("/clock", ChangeClockAsync).WithTags("Clock")
                .WithSummary("Change the policy time. Send null to use the real time.");
        }
    }

    private static async Task<Ok<QuoteMetrics>> ReadMetricsAsync(
        DateTimeOffset? from, DateTimeOffset? to, QuoteMetricsService metrics, CancellationToken cancellationToken) =>
        TypedResults.Ok(await metrics.CalculateAsync(from, to, cancellationToken));

    private static async Task<Ok<ErpSyncResponse>> SyncErpAsync(
        ClaimsPrincipal user, ErpSyncService erp, CancellationToken cancellationToken) =>
        TypedResults.Ok(new ErpSyncResponse(await erp.SyncAsync(user.GetUserId(), cancellationToken)));

    private static Ok<ClockResponse> ReadClock(IPolicyClock clock, TimeProvider time) =>
        TypedResults.Ok(new ClockResponse(clock.Now, clock.IsFixed, time.GetUtcNow()));

    private static async Task<Ok<ClockResponse>> ChangeClockAsync(
        ChangeClockRequest request, ClaimsPrincipal user, PolicyClockService service, IPolicyClock clock, TimeProvider time,
        CancellationToken cancellationToken)
    {
        await service.ChangeAsync(request.FixedTime, user.GetUserId(), cancellationToken);
        return ReadClock(clock, time);
    }
}
