namespace Ridgeline.Integrations.Stock;

public sealed class StockApiOptions
{
    public required Uri BaseUrl { get; init; }

    public int MaxPartsPerRequest { get; init; } = 50;

    public int MaxRetries { get; init; } = 4;

    /// <summary>Wait before the first retry. It doubles every time, with some randomness.</summary>
    public TimeSpan BaseDelay { get; init; } = TimeSpan.FromMilliseconds(500);

    public TimeSpan AttemptTimeout { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>Limit for all attempts and waits together.</summary>
    public TimeSpan TotalTimeout { get; init; } = TimeSpan.FromSeconds(20);
}
