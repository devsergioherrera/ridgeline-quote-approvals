using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Ridgeline.Api.Auth;
using Ridgeline.Api.Contracts;
using Ridgeline.Application.Rules;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Api.Endpoints;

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
