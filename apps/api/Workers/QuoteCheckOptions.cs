namespace Ridgeline.Api.Workers;

public sealed class QuoteCheckOptions
{
    public required TimeSpan PollInterval { get; init; }
}
