using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Ridgeline.Application.Ports;
using Ridgeline.Integrations.Drafts;
using Ridgeline.Integrations.Erp;
using Ridgeline.Integrations.Results;
using Ridgeline.Integrations.Stock;
using Ridgeline.Integrations.Time;

namespace Ridgeline.Integrations;

public static class IntegrationsRegistration
{
    public static IServiceCollection AddIntegrations(this IServiceCollection services, IConfiguration configuration)
    {
        StockApiOptions stock = Read<StockApiOptions>(configuration, "StockApi");
        services.AddSingleton(stock);
        services.AddSingleton(Read<ErpOptions>(configuration, "Erp"));
        services.AddSingleton(Read<DraftFileOptions>(configuration, "Drafts"));
        services.AddSingleton(Read<ResultFileOptions>(configuration, "Results"));
        services.AddSingleton(Read<PolicyClockOptions>(configuration, "PolicyClock"));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPolicyClock, PolicyClock>();
        services.AddScoped<IErpGateway, CsvErpGateway>();
        services.AddScoped<IDraftSource, JsonFileDraftSource>();
        services.AddScoped<IRoutingResultWriter, JsonRoutingResultWriter>();
        services
            .AddHttpClient<IStockGateway, HttpStockGateway>(client => client.BaseAddress = stock.BaseUrl)
            .AddResilienceHandler("stock-api", pipeline => pipeline
                .AddTimeout(stock.TotalTimeout)
                .AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = stock.MaxRetries,
                    BackoffType = DelayBackoffType.Exponential,
                    Delay = stock.BaseDelay,
                    UseJitter = true,
                })
                .AddTimeout(stock.AttemptTimeout));
        return services;
    }

    private static TOptions Read<TOptions>(IConfiguration configuration, string section)
        where TOptions : class =>
        configuration.GetRequiredSection(section).Get<TOptions>()
        ?? throw new InvalidOperationException($"Configuration section '{section}' is empty.");
}
