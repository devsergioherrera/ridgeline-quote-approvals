using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Pipelines.Steps;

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
