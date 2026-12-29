using Ridgeline.Application.Metrics;

namespace Ridgeline.Application.Ports;

public interface IQuoteTimingReader
{
    Task<IReadOnlyList<QuoteTiming>> ListAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken);
}
