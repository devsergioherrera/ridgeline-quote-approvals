using System.Globalization;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Domain.Quotes;

/// <summary>Every change writes its own audit entry, so a quote can never be saved without its history.</summary>
public sealed class Quote
{
    private readonly List<QuoteLine> _lines = [];
    private readonly List<ReviewFlag> _flags = [];
    private readonly List<ApprovalStep> _steps = [];
    private readonly List<AuditEntry> _auditEntries = [];

    private Quote()
    {
    }

    public Quote(QuoteDraft draft, UserId? receivedFrom, DateTimeOffset receivedAt)
    {
        draft.Validate();
        Id = Guid.CreateVersion7();
        DraftId = draft.DraftId;
        RfqId = draft.RfqId;
        CustomerId = draft.CustomerId;
        DraftCreatedAt = draft.CreatedAt;
        PreparedBy = draft.PreparedBy;
        ProposedDiscountPct = draft.ProposedDiscountPct;
        Fingerprint = draft.Fingerprint();
        ReceivedAt = receivedAt;
        _lines.AddRange(draft.Lines.Select(line => new QuoteLine(line)));
        Audit(AuditAction.DraftReceived, receivedFrom, receivedAt, null, detail: $"{_lines.Count} lines");
    }

    public Guid Id { get; private set; }

    /// <summary>The unique business key. Receiving it twice never creates a second quote.</summary>
    public DraftId DraftId { get; private set; }

    public string RfqId { get; private set; } = string.Empty;

    public CustomerId CustomerId { get; private set; }

    public UserId PreparedBy { get; private set; }

    public decimal ProposedDiscountPct { get; private set; }

    public string Fingerprint { get; private set; } = string.Empty;

    public DateTimeOffset DraftCreatedAt { get; private set; }

    public DateTimeOffset ReceivedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public QuoteStatus Status { get; private set; }

    public decimal? ListTotal { get; private set; }

    public decimal? NetTotal { get; private set; }

    public UserRole? RequiredRole { get; private set; }

    public UserId? ApproverId { get; private set; }

    public RuleId? RuleId { get; private set; }

    public DraftId? DuplicateOf { get; private set; }

    /// <summary>Grows with every change. Two people saving the same version cannot both win.</summary>
    public int Version { get; private set; }

    public IReadOnlyList<QuoteLine> Lines => _lines;

    public IReadOnlyList<ReviewFlag> Flags => _flags;

    public IReadOnlyList<ApprovalStep> Steps => _steps;

    public IReadOnlyList<AuditEntry> AuditEntries => _auditEntries;

    public bool HasOpenFlags => _flags.Exists(flag => flag.IsOpen);

    /// <summary>1 - (net total / total at list price), as a percentage. Not rounded, so limits stay exact.</summary>
    public decimal? EffectiveDiscountPct =>
        (ListTotal, NetTotal) switch
        {
            (null, _) or (_, null) => null,
            (0m, _) => 0m,
            (decimal list, decimal net) => (1m - (net / list)) * 100m,
        };

    public bool IsSameContentAs(QuoteDraft draft) =>
        Fingerprint == draft.Fingerprint()
        && CustomerId == draft.CustomerId
        && ProposedDiscountPct == draft.ProposedDiscountPct;

    public void MarkDuplicateOf(DraftId original, DateTimeOffset at)
    {
        DuplicateOf = original;
        MoveTo(QuoteStatus.Duplicate, AuditAction.DuplicateDetected, null, at, $"Same RFQ and lines as {original}");
        CompletedAt = at;
    }

    /// <summary>Returns true when a total that people may already have seen has changed.</summary>
    public bool ApplyPrices(IReadOnlyDictionary<PartNumber, LinePrice> prices, DateTimeOffset at)
    {
        decimal? previousNet = NetTotal;
        foreach (QuoteLine line in _lines)
        {
            line.SetPrice(prices.GetValueOrDefault(line.PartNumber, LinePrice.Unknown));
        }

        // One unknown price makes the total unknown. A partial total would look real and route wrongly.
        bool isComplete = _lines.TrueForAll(line => line.UnitPrice.HasValue);
        decimal discountFactor = 1m - (ProposedDiscountPct / 100m);
        ListTotal = isComplete ? _lines.Sum(line => line.ListPrice!.Value * line.Quantity) : null;
        NetTotal = isComplete ? _lines.Sum(line => line.UnitPrice!.Value * line.Quantity) * discountFactor : null;

        Audit(AuditAction.Priced, null, at, Status, "net_total", Format(previousNet), Format(NetTotal),
            $"Effective discount {Format(EffectiveDiscountPct) ?? "unknown"}%");
        return previousNet.HasValue && previousNet != NetTotal;
    }

    public void ApplyStock(IReadOnlyDictionary<PartNumber, StockReading> readings, DateTimeOffset at)
    {
        foreach (QuoteLine line in _lines)
        {
            line.SetStock(readings.GetValueOrDefault(line.PartNumber, StockReading.NotFound));
        }

        string detail = string.Join(", ", _lines.Select(line => $"line {line.Line}: {line.StockStatus} {line.StockTotal}".TrimEnd()));
        Audit(AuditAction.StockChecked, null, at, Status, detail: detail);
    }

    /// <summary>
    /// Raises a flag once per kind and line, so a problem a specialist already accepted does not come back on recheck.
    /// Use <paramref name="repeat"/> for events that are new each time they happen.
    /// </summary>
    public bool RaiseFlag(FlagKind kind, int? line, string reason, RuleId? ruleId, DateTimeOffset at, bool repeat = false)
    {
        if (!repeat && _flags.Exists(flag => flag.Kind == kind && flag.Line == line))
        {
            return false;
        }

        _flags.Add(new ReviewFlag(kind, line, reason, ruleId, at));
        Audit(AuditAction.FlagRaised, null, at, Status, "flag", null, kind.ToString(),
            line is null ? reason : $"Line {line}: {reason}");
        return true;
    }

    public void SetRoute(ApprovalRoute route, DateTimeOffset at)
    {
        string? before = ApproverId?.Value;
        RequiredRole = route.RequiredRole;
        ApproverId = route.ApproverId;
        RuleId = route.RuleId;
        Audit(AuditAction.RouteDecided, null, at, Status, "approver_id", before, ApproverId?.Value, route.Explanation);
    }

    public void SendToSpecialist(DateTimeOffset at)
    {
        AuditAction action = Status == QuoteStatus.Received ? AuditAction.SentToSpecialist : AuditAction.ReturnedToSpecialist;
        MoveTo(QuoteStatus.SpecialistReview, action, null, at, null);
        _steps.Add(new ApprovalStep(StepKind.Specialist, null, null, at));
    }

    public void AssignApprover(DateTimeOffset at)
    {
        if (ApproverId is not UserId approverId)
        {
            throw new StateConflictException($"{DraftId} has no approver to assign.");
        }

        MoveTo(QuoteStatus.AwaitingApprover, AuditAction.ApproverAssigned, null, at, $"Assigned to {approverId}");
        _steps.Add(new ApprovalStep(StepKind.Approver, approverId, RuleId, at));
    }

    /// <summary>Returns false when this user had already approved, so repeating the request is harmless.</summary>
    public bool Approve(User user, string? note, IReadOnlySet<long> acknowledgedFlagIds, DateTimeOffset at)
    {
        ApprovalStep? step = FindStepToDecide(user, Decision.Approved);
        if (step is null)
        {
            return false;
        }

        if (NetTotal is null)
        {
            throw new StateConflictException($"{DraftId} has lines without a price. Reject it and ask for a corrected draft.");
        }

        List<ReviewFlag> openFlags = _flags.FindAll(flag => flag.IsOpen);
        List<ReviewFlag> ignoredFlags = openFlags.FindAll(flag => !acknowledgedFlagIds.Contains(flag.Id));
        if (ignoredFlags.Count > 0)
        {
            throw new StateConflictException(
                $"{DraftId} has open flags. Acknowledge them first: "
                + string.Join("; ", ignoredFlags.Select(flag => $"{flag.Id} ({flag.Reason})")));
        }

        foreach (ReviewFlag flag in openFlags)
        {
            flag.Resolve(user.Id, at);
            Audit(AuditAction.FlagResolved, user.Id, at, Status, "flag", flag.Kind.ToString(), null, flag.Reason);
        }

        step.Decide(Decision.Approved, user.Id, note, at);
        if (step.Kind == StepKind.Specialist && RequiredRole is not null)
        {
            MoveTo(QuoteStatus.NeedsApproverCheck, AuditAction.SpecialistApproved, user.Id, at, note);
            return true;
        }

        MoveTo(QuoteStatus.Approved, AuditAction.Approved, user.Id, at, note);
        CompletedAt = at;
        return true;
    }

    /// <summary>Returns false when this user had already rejected it.</summary>
    public bool Reject(User user, string reason, DateTimeOffset at)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new InvalidInputException("A rejection needs a reason.");
        }

        ApprovalStep? step = FindStepToDecide(user, Decision.Rejected);
        if (step is null)
        {
            return false;
        }

        step.Decide(Decision.Rejected, user.Id, reason, at);
        MoveTo(QuoteStatus.Rejected, AuditAction.Rejected, user.Id, at, reason);
        CompletedAt = at;
        return true;
    }

    private ApprovalStep? FindStepToDecide(User user, Decision decision)
    {
        ApprovalStep? pending = _steps.Find(step => step.Decision == Decision.Pending);
        if (pending is not null && pending.CanBeDecidedBy(user))
        {
            return pending;
        }

        if (_steps.Exists(step => step.DecidedBy == user.Id && step.Decision == decision))
        {
            return null;
        }

        if (pending is null)
        {
            throw new StateConflictException($"{DraftId} is {Status} and is not waiting for a decision.");
        }

        throw new ForbiddenActionException(pending.Kind == StepKind.Specialist
            ? $"{DraftId} is waiting for a quote specialist."
            : $"{DraftId} can only be decided by {pending.AssignedTo}.");
    }

    private void MoveTo(QuoteStatus next, AuditAction action, UserId? actor, DateTimeOffset at, string? detail)
    {
        if (!QuoteTransitions.IsAllowed(Status, next))
        {
            throw new StateConflictException($"{DraftId} cannot go from {Status} to {next}.");
        }

        QuoteStatus before = Status;
        Status = next;
        Audit(action, actor, at, before, detail: detail);
    }

    private void Audit(
        AuditAction action, UserId? actor, DateTimeOffset at, QuoteStatus? statusBefore,
        string? field = null, string? valueBefore = null, string? valueAfter = null, string? detail = null)
    {
        Version++;
        _auditEntries.Add(new AuditEntry
        {
            OccurredAt = at,
            ActorId = actor,
            EntityType = AuditEntityType.Quote,
            EntityKey = DraftId.Value,
            Action = action,
            StatusBefore = statusBefore,
            StatusAfter = Status,
            Field = field,
            ValueBefore = valueBefore,
            ValueAfter = valueAfter,
            Detail = detail,
        });
    }

    private static string? Format(decimal? value) => value?.ToString("0.00##", CultureInfo.InvariantCulture);
}
