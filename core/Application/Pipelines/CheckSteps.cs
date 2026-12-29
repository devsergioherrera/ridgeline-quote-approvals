using Ridgeline.Application.Ports;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Application.Pipelines;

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

public sealed class PriceLinesStep(ICatalogRepository catalog) : IQuoteStep
{
    public async Task ExecuteAsync(QuoteContext context, CancellationToken cancellationToken)
    {
        Quote quote = context.Quote;
        HashSet<PartNumber> partNumbers = [.. quote.Lines.Select(line => line.PartNumber)];

        context.Customer = await catalog.FindCustomerAsync(quote.CustomerId, cancellationToken);
        IReadOnlyList<Product> products = await catalog.ListProductsAsync(partNumbers, cancellationToken);
        IReadOnlyList<ContractPrice> contracts = await catalog.ListContractPricesAsync(quote.CustomerId, cancellationToken);

        Dictionary<PartNumber, Product> productByPart = products.ToDictionary(product => product.PartNumber);
        ILookup<PartNumber, ContractPrice> contractsByPart = contracts.ToLookup(contract => contract.PartNumber);
        Dictionary<PartNumber, LinePrice> prices = partNumbers.ToDictionary(
            part => part,
            part => LinePrice.For(productByPart.GetValueOrDefault(part), [.. contractsByPart[part]], context.PolicyToday));

        decimal? previousNet = quote.NetTotal;
        if (quote.ApplyPrices(prices, context.RecordedAt))
        {
            context.RaiseFlag(FlagKind.PriceChanged, null,
                FormattableString.Invariant($"net total changed from {previousNet:0.00} to {quote.NetTotal:0.00} since the last review"),
                repeat: true);
        }

        if (context.Customer is null)
        {
            context.RaiseFlag(FlagKind.UnknownCustomer, null, $"customer {quote.CustomerId} is not in the reporting database");
        }

        foreach (QuoteLine line in quote.Lines)
        {
            FlagLine(context, line, productByPart.GetValueOrDefault(line.PartNumber), prices[line.PartNumber]);
        }
    }

    private static void FlagLine(QuoteContext context, QuoteLine line, Product? product, LinePrice price)
    {
        if (product is null)
        {
            context.RaiseFlag(FlagKind.UnknownProduct, line.Line, $"part {line.PartNumber} is not in the reporting database");
            return;
        }

        if (!product.IsActive)
        {
            string replacement = product.ReplacedBy is PartNumber part ? $", replaced by {part}" : string.Empty;
            context.RaiseFlag(FlagKind.DiscontinuedProduct, line.Line, $"part {line.PartNumber} is discontinued{replacement}");
        }

        if (price.ExpiredOn is DateOnly expiredOn)
        {
            context.RaiseFlag(FlagKind.ExpiredContract, line.Line, $"contract price expired on {expiredOn:yyyy-MM-dd}, list price used");
        }
    }
}

public sealed class CheckStockStep(IStockGateway stock) : IQuoteStep
{
    public async Task ExecuteAsync(QuoteContext context, CancellationToken cancellationToken)
    {
        HashSet<PartNumber> partNumbers = [.. context.Quote.Lines.Select(line => line.PartNumber)];
        IReadOnlyDictionary<PartNumber, StockReading> readings = await stock.ReadAsync(partNumbers, cancellationToken);
        context.Quote.ApplyStock(readings, context.RecordedAt);

        if (context.Quote.Lines.Any(line => line.StockStatus == StockStatus.Unavailable))
        {
            context.RaiseFlag(FlagKind.StockUnavailable, null, "stock unavailable after retries");
        }

        foreach (QuoteLine line in context.Quote.Lines.Where(line => line.StockStatus == StockStatus.NotFound))
        {
            context.RaiseFlag(FlagKind.PartNotInStockApi, line.Line, $"part {line.PartNumber} not found in the stock API");
        }
    }
}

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

public static class FlagReasons
{
    public static string Describe(Rule rule, IReadOnlyDictionary<Metric, decimal> facts) => rule.FlagKind switch
    {
        FlagKind.LowConfidence => FormattableString.Invariant($"extraction confidence {facts[Metric.ExtractionConfidence]:0.00}"),
        FlagKind.OutOfStock => "out of stock in all warehouses",
        FlagKind.InsufficientStock => FormattableString.Invariant(
            $"only {facts[Metric.TotalStock]:0} in stock, {facts[Metric.StockShortage]:0} short"),
        FlagKind.StaleStock => FormattableString.Invariant($"stock reading is {facts[Metric.StockAgeHours]:0.0} hours old"),
        FlagKind.StalePricing => FormattableString.Invariant($"reporting data is {facts[Metric.ExportAgeHours]:0.0} hours old"),
        _ => rule.Name,
    };
}
