namespace Ridgeline.Application.Pipelines;

public interface IQuoteStep
{
    Task ExecuteAsync(QuoteContext context, CancellationToken cancellationToken);
}
