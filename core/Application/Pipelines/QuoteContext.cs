using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Application.Pipelines;

/// <summary>What the steps of one pipeline run share.</summary>
public sealed class QuoteContext(Quote quote, RuleEngine rules, DateTimeOffset policyNow, DateTimeOffset recordedAt)
{
    public Quote Quote { get; } = quote;

    public RuleEngine Rules { get; } = rules;

    /// <summary>Time used to apply the policy.</summary>
    public DateTimeOffset PolicyNow { get; } = policyNow;

    /// <summary>Real time, used for the audit.</summary>
    public DateTimeOffset RecordedAt { get; } = recordedAt;

    public DateOnly PolicyToday => DateOnly.FromDateTime(PolicyNow.DateTime);

    public Customer? Customer { get; set; }

    public bool HasNewFlags { get; private set; }

    /// <summary>When true, the remaining steps do not run.</summary>
    public bool IsFinished { get; private set; }

    public void Finish() => IsFinished = true;

    public void RaiseFlag(FlagKind kind, int? line, string reason, Rule? rule = null, bool repeat = false) =>
        HasNewFlags |= Quote.RaiseFlag(kind, line, reason, rule?.Id, RecordedAt, repeat);
}
