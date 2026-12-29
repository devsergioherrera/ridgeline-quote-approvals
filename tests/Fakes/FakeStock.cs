using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Tests.Fakes;

public sealed class FakeStock : IStockGateway
{
    public Dictionary<PartNumber, StockReading> Readings { get; } = [];

    public bool IsDown { get; set; }

    public Task<IReadOnlyDictionary<PartNumber, StockReading>> ReadAsync(
        IReadOnlyCollection<PartNumber> partNumbers, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<PartNumber, StockReading>>(partNumbers.ToDictionary(
            part => part,
            part => IsDown ? StockReading.Unavailable : Readings.GetValueOrDefault(part, StockReading.NotFound)));
}
