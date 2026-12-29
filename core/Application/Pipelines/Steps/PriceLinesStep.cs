using Ridgeline.Application.Ports;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Pipelines.Steps;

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
