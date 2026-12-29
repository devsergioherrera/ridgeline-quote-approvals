using Ridgeline.Application.Ports;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Application.Pipelines.Steps;

/// <summary>Raises a flag for every line and quote rule that matches.</summary>
public sealed class RaiseRuleFlagsStep(ICatalogRepository catalog) : IQuoteStep
{
    public async Task ExecuteAsync(QuoteContext context, CancellationToken cancellationToken)
    {
        foreach (QuoteLine line in context.Quote.Lines)
        {
            Raise(context, RuleKind.LineFlag, line.Line, LineFacts(line, context.PolicyNow));
        }

        DateTimeOffset? exportedAt = await catalog.FindLatestExportTimeAsync(cancellationToken);
        Raise(context, RuleKind.QuoteFlag, null, QuoteFacts(context.Quote, exportedAt, context.PolicyNow));
    }

    private static void Raise(QuoteContext context, RuleKind kind, int? line, Dictionary<Metric, decimal> facts)
    {
        foreach (Rule rule in context.Rules.AllMatches(kind, facts))
        {
            context.RaiseFlag(rule.FlagKind!.Value, line, FlagReasons.Describe(rule, facts), rule);
        }
    }

    private static Dictionary<Metric, decimal> LineFacts(QuoteLine line, DateTimeOffset now)
    {
        Dictionary<Metric, decimal> facts = new() { [Metric.ExtractionConfidence] = line.ExtractionConfidence };
        if (line.StockTotal is int total)
        {
            facts[Metric.TotalStock] = total;
            facts[Metric.StockShortage] = line.Quantity - total;
        }

        if (line.StockAsOf is DateTimeOffset asOf)
        {
            facts[Metric.StockAgeHours] = (decimal)(now - asOf).TotalHours;
        }

        return facts;
    }

    private static Dictionary<Metric, decimal> QuoteFacts(Quote quote, DateTimeOffset? exportedAt, DateTimeOffset now)
    {
        Dictionary<Metric, decimal> facts = ApprovalFacts.For(quote);
        if (exportedAt is DateTimeOffset exported)
        {
            facts[Metric.ExportAgeHours] = (decimal)(now - exported).TotalHours;
        }

        return facts;
    }
}
