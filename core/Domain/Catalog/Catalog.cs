using Ridgeline.Domain.Common;
using Ridgeline.Domain.Users;

namespace Ridgeline.Domain.Catalog;

public sealed record Customer(CustomerId Id, string Name, Region Region, string PricingTier);

public sealed record Product(
    PartNumber PartNumber, string Description, string Unit, decimal ListPrice, bool IsActive, PartNumber? ReplacedBy);

public sealed record ContractPrice(
    CustomerId CustomerId, PartNumber PartNumber, decimal Price, DateOnly ValidFrom, DateOnly ValidTo)
{
    public bool IsValidOn(DateOnly date) => ValidFrom <= date && date <= ValidTo;
}

public enum PriceSource
{
    None,
    List,
    Contract,
}

/// <param name="ExpiredOn">Set when a contract price exists but is no longer valid.</param>
public sealed record LinePrice(decimal? ListPrice, decimal? UnitPrice, PriceSource Source, DateOnly? ExpiredOn)
{
    public static readonly LinePrice Unknown = new(null, null, PriceSource.None, null);

    /// <summary>Contract price when valid today, list price otherwise.</summary>
    public static LinePrice For(Product? product, IReadOnlyList<ContractPrice> contracts, DateOnly today)
    {
        if (product is null)
        {
            return Unknown;
        }

        ContractPrice? valid = contracts.FirstOrDefault(contract => contract.IsValidOn(today));
        if (valid is not null)
        {
            return new LinePrice(product.ListPrice, valid.Price, PriceSource.Contract, null);
        }

        ContractPrice? expired = contracts.Where(contract => contract.ValidTo < today).MaxBy(contract => contract.ValidTo);
        return new LinePrice(product.ListPrice, product.ListPrice, PriceSource.List, expired?.ValidTo);
    }
}
