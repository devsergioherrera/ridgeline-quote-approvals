using Ridgeline.Application.Checks;
using Ridgeline.Application.Ports;
using Ridgeline.Application.Results;
using Ridgeline.Domain.Common;

namespace Ridgeline.Api.Workers;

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
