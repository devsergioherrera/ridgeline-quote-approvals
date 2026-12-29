using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Users;

namespace Ridgeline.Application.Metrics;

public sealed record QuoteTiming(
    QuoteStatus Status, UserRole? RequiredRole, DateTimeOffset ReceivedAt, DateTimeOffset? CompletedAt);
