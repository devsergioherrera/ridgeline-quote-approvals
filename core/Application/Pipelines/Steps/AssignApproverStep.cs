namespace Ridgeline.Application.Pipelines.Steps;

public sealed class AssignApproverStep : IQuoteStep
{
    public Task ExecuteAsync(QuoteContext context, CancellationToken cancellationToken)
    {
        // The specialist signed something different from what we see now, so a specialist must look again.
        if (context.HasNewFlags || context.Quote.ApproverId is null)
        {
            context.Quote.SendToSpecialist(context.RecordedAt);
        }
        else
        {
            context.Quote.AssignApprover(context.RecordedAt);
        }

        return Task.CompletedTask;
    }
}
