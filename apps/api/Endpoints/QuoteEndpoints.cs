using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Ridgeline.Api.Auth;
using Ridgeline.Api.Contracts;
using Ridgeline.Application.Decisions;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Api.Endpoints;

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
