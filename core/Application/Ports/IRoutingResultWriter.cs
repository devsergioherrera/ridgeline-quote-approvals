using Ridgeline.Application.Results;

namespace Ridgeline.Application.Ports;

public interface IRoutingResultWriter
{
    Task WriteAsync(IReadOnlyList<RoutingResult> results, CancellationToken cancellationToken);
}
