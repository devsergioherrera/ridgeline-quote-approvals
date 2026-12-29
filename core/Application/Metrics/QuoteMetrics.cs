using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Metrics;

/// <param name="MeanSecondsToApproval">From received to approved. Null when nothing is approved yet.</param>
public sealed record QuoteMetrics(
    int ReceivedCount,
    int ApprovedCount,
    IReadOnlyDictionary<QuoteStatus, int> CountByStatus,
    double? MeanSecondsToApproval,
    double? MeanSecondsSpecialistOnly,
    double? MeanSecondsApproverRequired);
