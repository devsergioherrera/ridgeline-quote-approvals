using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Ports;

public interface IDraftSource
{
    Task<IReadOnlyList<QuoteDraft>> ReadAllAsync(CancellationToken cancellationToken);
}
