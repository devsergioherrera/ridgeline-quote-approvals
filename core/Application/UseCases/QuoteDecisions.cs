using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Users;

namespace Ridgeline.Application.UseCases;

public sealed class QuoteDecisionService(
    IQuoteRepository quotes, IUserRepository users, IUnitOfWork unitOfWork, ICheckSignal signal, TimeProvider time)
{
    private static readonly HashSet<long> NoFlags = [];

    public async Task<Quote> ApproveAsync(
        DraftId draftId, UserId userId, string? note, IReadOnlySet<long> acknowledgedFlagIds, CancellationToken cancellationToken)
    {
        (Quote quote, User user) = await LoadAsync(draftId, userId, cancellationToken);
        if (quote.Approve(user, note, acknowledgedFlagIds, time.GetUtcNow()))
        {
            await unitOfWork.SaveAsync(cancellationToken);
            signal.Notify();
        }

        return quote;
    }

    public async Task<Quote> RejectAsync(DraftId draftId, UserId userId, string reason, CancellationToken cancellationToken)
    {
        (Quote quote, User user) = await LoadAsync(draftId, userId, cancellationToken);
        if (quote.Reject(user, reason, time.GetUtcNow()))
        {
            await unitOfWork.SaveAsync(cancellationToken);
        }

        return quote;
    }

    /// <summary>Each quote gets its own check, transaction and audit entry. Quotes with open flags are refused.</summary>
    public async Task<IReadOnlyList<BulkApprovalResult>> ApproveManyAsync(
        IReadOnlyList<DraftId> draftIds, UserId userId, string? note, CancellationToken cancellationToken)
    {
        List<BulkApprovalResult> results = [];
        foreach (DraftId draftId in draftIds.Distinct())
        {
            try
            {
                Quote quote = await ApproveAsync(draftId, userId, note, NoFlags, cancellationToken);
                results.Add(new BulkApprovalResult(draftId, true, quote.Status, null));
            }
            catch (DomainException exception)
            {
                unitOfWork.Discard();
                results.Add(new BulkApprovalResult(draftId, false, null, exception.Message));
            }
        }

        return results;
    }

    private async Task<(Quote Quote, User User)> LoadAsync(DraftId draftId, UserId userId, CancellationToken cancellationToken)
    {
        User user = await users.FindAsync(userId, cancellationToken)
            ?? throw new ForbiddenActionException($"User {userId} is unknown.");
        Quote quote = await quotes.FindAsync(draftId, cancellationToken)
            ?? throw new EntityNotFoundException($"{draftId} was not found.");
        return (quote, user);
    }
}

public sealed record BulkApprovalResult(DraftId DraftId, bool IsApproved, QuoteStatus? Status, string? Error);
