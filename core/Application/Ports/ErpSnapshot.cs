using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Users;

namespace Ridgeline.Application.Ports;

public sealed record ErpSnapshot(
    DateTimeOffset ExportedAt,
    IReadOnlyList<Customer> Customers,
    IReadOnlyList<Product> Products,
    IReadOnlyList<ContractPrice> ContractPrices,
    IReadOnlyList<User> Users);
