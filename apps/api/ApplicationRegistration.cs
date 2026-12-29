using Ridgeline.Application.Pipelines;
using Ridgeline.Application.UseCases;

namespace Ridgeline.Api;

public static class ApplicationRegistration
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<DetectDuplicateStep>();
        services.AddScoped<PriceLinesStep>();
        services.AddScoped<CheckStockStep>();
        services.AddScoped<RaiseRuleFlagsStep>();
        services.AddScoped<DecideRouteStep>();
        services.AddScoped<SendToSpecialistStep>();
        services.AddScoped<AssignApproverStep>();
        services.AddScoped<DraftReceivedPipeline>();
        services.AddScoped<ApproverRequiredPipeline>();

        services.AddScoped<DraftIntakeService>();
        services.AddScoped<QuoteCheckService>();
        services.AddScoped<QuoteDecisionService>();
        services.AddScoped<RuleService>();
        services.AddScoped<ErpSyncService>();
        services.AddScoped<QuoteMetricsService>();
        services.AddScoped<PolicyClockService>();
        services.AddScoped<RoutingResultExporter>();
        return services;
    }
}
