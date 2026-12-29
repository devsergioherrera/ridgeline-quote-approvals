using Ridgeline.Domain.Common;
using Ridgeline.Domain.Users;

namespace Ridgeline.Domain.Catalog;

public sealed record Customer(CustomerId Id, string Name, Region Region, string PricingTier);
