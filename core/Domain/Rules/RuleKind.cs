namespace Ridgeline.Domain.Rules;

public enum RuleKind
{
    /// <summary>The first match, by priority, decides who approves.</summary>
    Approval,

    /// <summary>Every match raises a flag on one line.</summary>
    LineFlag,

    /// <summary>Every match raises a flag on the whole quote.</summary>
    QuoteFlag,

    /// <summary>A match confirms that a repeated draft is a duplicate.</summary>
    Duplicate,
}
