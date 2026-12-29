using Microsoft.EntityFrameworkCore;
using Ridgeline.Application.Erp;
using Ridgeline.Application.Rules;
using Ridgeline.Persistence;

namespace Ridgeline.Api.Workers;

public static class StartupTasks
{
    /// <summary>Safe to run on every start: each step does nothing when its work is already done.</summary>
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
        IServiceProvider services = scope.ServiceProvider;
        await services.GetRequiredService<RidgelineDbContext>().Database.MigrateAsync();
        await services.GetRequiredService<RuleService>().SeedAsync(CancellationToken.None);
        try
        {
            await services.GetRequiredService<ErpSyncService>().SyncAsync(null, CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or FormatException)
        {
            app.Logger.LogError(exception, "ERP export could not be read. Continuing with the last copy");
        }
    }
}
