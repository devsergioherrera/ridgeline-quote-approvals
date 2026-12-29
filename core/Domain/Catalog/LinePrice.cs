namespace Ridgeline.Domain.Catalog;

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
