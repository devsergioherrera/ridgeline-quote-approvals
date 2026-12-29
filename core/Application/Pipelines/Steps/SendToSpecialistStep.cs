namespace Ridgeline.Application.Pipelines.Steps;

public sealed class SendToSpecialistStep : IQuoteStep
{
    public Task ExecuteAsync(QuoteContext context, CancellationToken cancellationToken)
    {
        context.Quote.SendToSpecialist(context.RecordedAt);
        return Task.CompletedTask;
    }
}
