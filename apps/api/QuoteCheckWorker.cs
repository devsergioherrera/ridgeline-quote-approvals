using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Application.Ports;
using Ridgeline.Application.UseCases;
using Ridgeline.Domain.Common;
using Ridgeline.Persistence;

namespace Ridgeline.Api;

/// <summary>
/// Finds quotes by status and runs their pipeline. It starts with whatever a previous run left unfinished,
/// so a crash or restart never loses a quote.
/// </summary>
public sealed class QuoteCheckWorker(
    IServiceScopeFactory scopes, CheckSignal signal, QuoteCheckOptions options, ILogger<QuoteCheckWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunPendingChecksAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Could not look for pending quotes. Trying again soon");
            }

            await signal.WaitAsync(options.PollInterval, stoppingToken);
        }
    }

    private async Task RunPendingChecksAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<DraftId> pending;
        await using (AsyncServiceScope scope = scopes.CreateAsyncScope())
        {
            pending = await scope.ServiceProvider.GetRequiredService<IQuoteRepository>().ListNeedingCheckAsync(cancellationToken);
        }

        if (pending.Count == 0)
        {
            return;
        }

        logger.LogInformation("Checking {Count} pending quotes", pending.Count);
        foreach (DraftId draftId in pending)
        {
            await CheckAsync(draftId, cancellationToken);
        }

        await using AsyncServiceScope exportScope = scopes.CreateAsyncScope();
        await exportScope.ServiceProvider.GetRequiredService<RoutingResultExporter>().ExportAsync(cancellationToken);
    }

    /// <summary>Each quote has its own scope and transaction, so one failure cannot affect the others.</summary>
    private async Task CheckAsync(DraftId draftId, CancellationToken cancellationToken)
    {
        try
        {
            await using AsyncServiceScope scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<QuoteCheckService>().CheckAsync(draftId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Check failed for {DraftId}. Its status is unchanged and it will run again", draftId);
        }
    }
}

public sealed class CheckSignal : ICheckSignal
{
    private readonly Channel<bool> _channel = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    public void Notify() => _channel.Writer.TryWrite(true);

    /// <summary>Returns after a signal or after the interval, whichever comes first.</summary>
    public async Task WaitAsync(TimeSpan interval, CancellationToken cancellationToken)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(interval);
        try
        {
            await _channel.Reader.ReadAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The interval passed without a signal.
        }
    }
}

public sealed class QuoteCheckOptions
{
    public required TimeSpan PollInterval { get; init; }
}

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
