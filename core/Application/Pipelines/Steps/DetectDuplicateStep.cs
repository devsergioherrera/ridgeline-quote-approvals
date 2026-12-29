using Ridgeline.Application.Ports;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Application.Pipelines.Steps;

public sealed class DetectDuplicateStep(IQuoteRepository quotes) : IQuoteStep
{
    public async Task ExecuteAsync(QuoteContext context, CancellationToken cancellationToken)
    {
        Quote? original = await quotes.FindOriginalAsync(context.Quote, cancellationToken);
        if (original is null)
        {
            return;
        }

        TimeSpan gap = (context.Quote.DraftCreatedAt - original.DraftCreatedAt).Duration();
        Dictionary<Metric, decimal> facts = new() { [Metric.HoursSinceOriginal] = (decimal)gap.TotalHours };
        if (context.Rules.FirstMatch(RuleKind.Duplicate, facts) is not null)
        {
            context.Quote.MarkDuplicateOf(original.DraftId, context.RecordedAt);
            context.Finish();
        }
    }
}
