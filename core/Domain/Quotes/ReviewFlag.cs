using Ridgeline.Domain.Common;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Domain.Quotes;

public sealed class ReviewFlag
{
    private ReviewFlag()
    {
    }

    internal ReviewFlag(FlagKind kind, int? line, string reason, RuleId? ruleId, DateTimeOffset raisedAt)
    {
        Kind = kind;
        Line = line;
        Reason = reason;
        RuleId = ruleId;
        RaisedAt = raisedAt;
    }

    public long Id { get; private set; }

    public FlagKind Kind { get; private set; }

    /// <summary>Null when the flag is about the whole quote.</summary>
    public int? Line { get; private set; }

    public string Reason { get; private set; } = string.Empty;

    public RuleId? RuleId { get; private set; }

    public DateTimeOffset RaisedAt { get; private set; }

    public UserId? ResolvedBy { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }

    public bool IsOpen => ResolvedAt is null;

    internal void Resolve(UserId userId, DateTimeOffset at)
    {
        ResolvedBy = userId;
        ResolvedAt = at;
    }
}
