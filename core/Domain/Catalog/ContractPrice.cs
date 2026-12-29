using Ridgeline.Domain.Common;

namespace Ridgeline.Domain.Catalog;

public sealed record ContractPrice(
    CustomerId CustomerId, PartNumber PartNumber, decimal Price, DateOnly ValidFrom, DateOnly ValidTo)
{
    public bool IsValidOn(DateOnly date) => ValidFrom <= date && date <= ValidTo;
}
