using Ridgeline.Application.Pipelines;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Application.UseCases;

/// <summary>
/// Picks the pipeline from the quote status. The result is saved in one transaction, so a crash
/// leaves the status unchanged and the check simply runs again.
/// </summary>
public sealed class QuoteCheckService(
    IQuoteRepository quotes,
    IRuleRepository rules,
    IUnitOfWork unitOfWork,
    IPolicyClock policyClock,
    TimeProvider time,
    DraftReceivedPipeline draftReceived,
    ApproverRequiredPipeline approverRequired)
{
    private readonly IReadOnlyList<QuotePipeline> _pipelines = [draftReceived, approverRequired];

    /// <summary>Returns false when the quote no longer needs a check.</summary>
    public async Task<bool> CheckAsync(DraftId draftId, CancellationToken cancellationToken)
    {
        Quote quote = await quotes.FindAsync(draftId, cancellationToken)
            ?? throw new EntityNotFoundException($"{draftId} was not found.");
        QuotePipeline? pipeline = _pipelines.FirstOrDefault(candidate => candidate.Handles == quote.Status);
        if (pipeline is null)
        {
            return false;
        }

        RuleEngine engine = new(await rules.ListAsync(cancellationToken));
        await pipeline.RunAsync(new QuoteContext(quote, engine, policyClock.Now, time.GetUtcNow()), cancellationToken);
        await unitOfWork.SaveAsync(cancellationToken);
        return true;
    }
}
