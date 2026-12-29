using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Ports;

public interface IStockGateway
{
    /// <summary>Never throws for a stock API failure: those parts come back as unavailable.</summary>
    Task<IReadOnlyDictionary<PartNumber, StockReading>> ReadAsync(
        IReadOnlyCollection<PartNumber> partNumbers, CancellationToken cancellationToken);
}
