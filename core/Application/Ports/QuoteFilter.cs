using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Ports;

public sealed record QuoteFilter(QuoteStatus? Status, UserId? ApproverId);
