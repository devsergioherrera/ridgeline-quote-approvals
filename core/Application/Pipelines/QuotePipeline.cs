using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Pipelines;

/// <summary>Runs its steps in order. <paramref name="handles"/> is the status that asks for this pipeline.</summary>
public abstract class QuotePipeline(QuoteStatus handles, IReadOnlyList<IQuoteStep> steps)
{
    public QuoteStatus Handles { get; } = handles;

    public async Task RunAsync(QuoteContext context, CancellationToken cancellationToken)
    {
        foreach (IQuoteStep step in steps)
        {
            if (context.IsFinished)
            {
                return;
            }

            await step.ExecuteAsync(context, cancellationToken);
        }
    }
}
