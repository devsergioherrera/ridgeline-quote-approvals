using Ridgeline.Application.Ports;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Users;

namespace Ridgeline.Application.UseCases;

public sealed class QuoteMetricsService(IQuoteTimingReader timings)
{
    public async Task<QuoteMetrics> CalculateAsync(
        DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken)
    {
        IReadOnlyList<QuoteTiming> all = await timings.ListAsync(from, to, cancellationToken);
        List<QuoteTiming> approved = [.. all.Where(timing => timing.Status == QuoteStatus.Approved)];
        Dictionary<QuoteStatus, int> byStatus = Enum.GetValues<QuoteStatus>()
            .ToDictionary(status => status, status => all.Count(timing => timing.Status == status));

        return new QuoteMetrics(
            all.Count,
            approved.Count,
            byStatus,
            MeanSeconds(approved),
            MeanSeconds([.. approved.Where(timing => timing.RequiredRole is null)]),
            MeanSeconds([.. approved.Where(timing => timing.RequiredRole is not null)]));
    }

    private static double? MeanSeconds(List<QuoteTiming> approved) =>
        approved.Count == 0
            ? null
            : Math.Round(approved.Average(timing => (timing.CompletedAt!.Value - timing.ReceivedAt).TotalSeconds), 2);
}

/// <param name="MeanSecondsToApproval">From received to approved. Null when nothing is approved yet.</param>
public sealed record QuoteMetrics(
    int ReceivedCount,
    int ApprovedCount,
    IReadOnlyDictionary<QuoteStatus, int> CountByStatus,
    double? MeanSecondsToApproval,
    double? MeanSecondsSpecialistOnly,
    double? MeanSecondsApproverRequired);

public sealed record QuoteTiming(
    QuoteStatus Status, UserRole? RequiredRole, DateTimeOffset ReceivedAt, DateTimeOffset? CompletedAt);
