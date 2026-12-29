using Ridgeline.Application.UseCases;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Users;

namespace Ridgeline.Application.Ports;

/// <summary>Read-only on purpose: there is no way to write to SAP through this port.</summary>
public interface IErpGateway
{
    Task<ErpSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken);
}

public sealed record ErpSnapshot(
    DateTimeOffset ExportedAt,
    IReadOnlyList<Customer> Customers,
    IReadOnlyList<Product> Products,
    IReadOnlyList<ContractPrice> ContractPrices,
    IReadOnlyList<User> Users);

public interface IStockGateway
{
    /// <summary>Never throws for a stock API failure: those parts come back as unavailable.</summary>
    Task<IReadOnlyDictionary<PartNumber, StockReading>> ReadAsync(
        IReadOnlyCollection<PartNumber> partNumbers, CancellationToken cancellationToken);
}

public interface IDraftSource
{
    Task<IReadOnlyList<QuoteDraft>> ReadAllAsync(CancellationToken cancellationToken);
}

public interface IRoutingResultWriter
{
    Task WriteAsync(IReadOnlyList<RoutingResult> results, CancellationToken cancellationToken);
}

/// <summary>
/// The time the approval policy believes it is: contract validity, data age, out-of-office dates.
/// Audit entries and metrics use the real time instead (<see cref="TimeProvider"/>).
/// </summary>
public interface IPolicyClock
{
    DateTimeOffset Now { get; }

    bool IsFixed { get; }

    /// <summary>Fixes the policy time. Null returns to the real time.</summary>
    void Set(DateTimeOffset? fixedTime);
}

/// <summary>Wakes the worker early. Losing a signal is harmless, because the work is found by status.</summary>
public interface ICheckSignal
{
    void Notify();
}
