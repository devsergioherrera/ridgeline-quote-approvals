using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Ridgeline.Api.Auth;
using Ridgeline.Api.Contracts;
using Ridgeline.Application.Intake;
using Ridgeline.Application.Ports;
using Ridgeline.Application.Results;

namespace Ridgeline.Api.Endpoints;

public static class DraftEndpoints
{
    public static void MapDraftEndpoints(this IEndpointRouteBuilder routes)
    {
        RouteGroupBuilder group = routes.MapGroup("/drafts").WithTags("Drafts");
        group.MapPost("/", ReceiveAsync).WithSummary("Receive one draft. Sending it again changes nothing.");
        group.MapPost("/bulk", ReceiveManyAsync).WithSummary("Receive many drafts.");
        group.MapPost("/import-sample", ImportSampleAsync).WithSummary("Load the 10 sample drafts from the data file.");
    }

    private static async Task<Results<Accepted<ReceiveResponse>, Ok<ReceiveResponse>, Conflict<ReceiveResponse>, BadRequest<ReceiveResponse>>>
        ReceiveAsync(DraftPayload draft, ClaimsPrincipal user, DraftIntakeService intake, CancellationToken cancellationToken)
    {
        ReceiveResponse response = ReceiveResponse.From(
            await intake.ReceiveAsync(draft.ToDraft(), user.GetUserId(), cancellationToken));
        return response.Outcome switch
        {
            ReceiveOutcome.Created => TypedResults.Accepted($"/quotes/{Uri.EscapeDataString(response.DraftId)}", response),
            ReceiveOutcome.AlreadyReceived => TypedResults.Ok(response),
            ReceiveOutcome.Conflict => TypedResults.Conflict(response),
            _ => TypedResults.BadRequest(response),
        };
    }

    private static async Task<Ok<IReadOnlyList<ReceiveResponse>>> ReceiveManyAsync(
        IReadOnlyList<DraftPayload> drafts, ClaimsPrincipal user, DraftIntakeService intake, CancellationToken cancellationToken)
    {
        IReadOnlyList<ReceiveResult> results = await intake.ReceiveManyAsync(
            [.. drafts.Select(draft => draft.ToDraft())], user.GetUserId(), cancellationToken);
        return TypedResults.Ok<IReadOnlyList<ReceiveResponse>>([.. results.Select(ReceiveResponse.From)]);
    }

    private static async Task<Ok<IReadOnlyList<ReceiveResponse>>> ImportSampleAsync(
        ClaimsPrincipal user, IDraftSource source, DraftIntakeService intake, RoutingResultExporter exporter,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<ReceiveResult> results = await intake.ReceiveManyAsync(
            await source.ReadAllAsync(cancellationToken), user.GetUserId(), cancellationToken);

        // On a repeated import nothing is pending, so the worker would not write the results file again.
        await exporter.ExportAsync(cancellationToken);
        return TypedResults.Ok<IReadOnlyList<ReceiveResponse>>([.. results.Select(ReceiveResponse.From)]);
    }
}
