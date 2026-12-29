using Ridgeline.Domain.Common;

namespace Ridgeline.Domain.Catalog;

public sealed record Product(
    PartNumber PartNumber, string Description, string Unit, decimal ListPrice, bool IsActive, PartNumber? ReplacedBy);
