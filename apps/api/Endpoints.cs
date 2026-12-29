using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Ridgeline.Application.Ports;
using Ridgeline.Application.UseCases;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;
using Ridgeline.Integrations;

namespace Ridgeline.Api;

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

public static class QuoteEndpoints
{
    public static void MapQuoteEndpoints(this IEndpointRouteBuilder routes)
    {
        RouteGroupBuilder group = routes.MapGroup("/quotes").WithTags("Quotes");
        group.MapGet("/", ListAsync).WithSummary("List quotes, by status or approver.");
        group.MapGet("/{draftId}", FindAsync).WithSummary("See one quote with its lines, flags and steps.");
        group.MapPost("/{draftId}/approve", ApproveAsync).WithSummary("Approve as a specialist or as the assigned approver.");
        group.MapPost("/{draftId}/reject", RejectAsync).WithSummary("Reject with a reason.");
        group.MapPost("/bulk-approve", ApproveManyAsync).WithSummary("Approve many quotes. Quotes with open flags are refused.");
    }

    private static async Task<Ok<IReadOnlyList<QuoteResponse>>> ListAsync(
        QuoteStatus? status, [FromQuery(Name = "approver_id")] string? approverId, IQuoteRepository quotes,
        CancellationToken cancellationToken)
    {
        QuoteFilter filter = new(status, approverId is null ? null : new UserId(approverId));
        IReadOnlyList<Quote> found = await quotes.ListAsync(filter, cancellationToken);
        return TypedResults.Ok<IReadOnlyList<QuoteResponse>>([.. found.Select(QuoteResponse.From)]);
    }

    private static async Task<Ok<QuoteResponse>> FindAsync(
        string draftId, IQuoteRepository quotes, CancellationToken cancellationToken)
    {
        Quote quote = await quotes.FindAsync(new DraftId(draftId), cancellationToken)
            ?? throw new EntityNotFoundException($"{draftId} was not found.");
        return TypedResults.Ok(QuoteResponse.From(quote));
    }

    private static async Task<Ok<QuoteResponse>> ApproveAsync(
        string draftId, ApproveRequest request, ClaimsPrincipal user, QuoteDecisionService decisions,
        CancellationToken cancellationToken)
    {
        HashSet<long> acknowledged = [.. request.AcknowledgedFlagIds ?? []];
        Quote quote = await decisions.ApproveAsync(
            new DraftId(draftId), user.GetUserId(), request.Note, acknowledged, cancellationToken);
        return TypedResults.Ok(QuoteResponse.From(quote));
    }

    private static async Task<Ok<QuoteResponse>> RejectAsync(
        string draftId, RejectRequest request, ClaimsPrincipal user, QuoteDecisionService decisions,
        CancellationToken cancellationToken)
    {
        Quote quote = await decisions.RejectAsync(new DraftId(draftId), user.GetUserId(), request.Reason, cancellationToken);
        return TypedResults.Ok(QuoteResponse.From(quote));
    }

    private static async Task<Ok<IReadOnlyList<BulkApprovalResponse>>> ApproveManyAsync(
        BulkApproveRequest request, ClaimsPrincipal user, QuoteDecisionService decisions, CancellationToken cancellationToken)
    {
        IReadOnlyList<BulkApprovalResult> results = await decisions.ApproveManyAsync(
            [.. request.DraftIds.Select(id => new DraftId(id))], user.GetUserId(), request.Note, cancellationToken);
        return TypedResults.Ok<IReadOnlyList<BulkApprovalResponse>>([.. results.Select(BulkApprovalResponse.From)]);
    }
}

public static class RuleEndpoints
{
    public static void MapRuleEndpoints(this IEndpointRouteBuilder routes)
    {
        RouteGroupBuilder group = routes.MapGroup("/rules").WithTags("Rules");
        group.MapGet("/", ListAsync).WithSummary("List the approval, flag and duplicate rules.");
        group.MapPost("/", CreateAsync).WithSummary("Add a rule (U04 or U05).");
        group.MapPut("/{ruleId:int}", ChangeAsync).WithSummary("Change or deactivate a rule (U04 or U05).");
    }

    private static async Task<Ok<IReadOnlyList<RuleResponse>>> ListAsync(RuleService rules, CancellationToken cancellationToken)
    {
        IReadOnlyList<Rule> found = await rules.ListAsync(cancellationToken);
        return TypedResults.Ok<IReadOnlyList<RuleResponse>>([.. found.Select(RuleResponse.From)]);
    }

    private static async Task<Created<RuleResponse>> CreateAsync(
        RuleRequest request, ClaimsPrincipal user, RuleService rules, CancellationToken cancellationToken)
    {
        Rule rule = await rules.CreateAsync(request.ToDefinition(), user.GetUserId(), cancellationToken);
        return TypedResults.Created($"/rules/{rule.Id}", RuleResponse.From(rule));
    }

    private static async Task<Ok<RuleResponse>> ChangeAsync(
        int ruleId, RuleRequest request, ClaimsPrincipal user, RuleService rules, CancellationToken cancellationToken)
    {
        Rule rule = await rules.ChangeAsync(
            new RuleId(ruleId), request.ToDefinition(), user.GetUserId(), cancellationToken);
        return TypedResults.Ok(RuleResponse.From(rule));
    }
}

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
