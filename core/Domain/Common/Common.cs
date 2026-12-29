namespace Ridgeline.Domain.Common;

public readonly record struct DraftId(string Value)
{
    public override string ToString() => Value;
}

public readonly record struct CustomerId(string Value)
{
    public override string ToString() => Value;
}

public readonly record struct PartNumber(string Value)
{
    public override string ToString() => Value;
}

public readonly record struct UserId(string Value)
{
    public override string ToString() => Value;
}

public readonly record struct RuleId(int Value)
{
    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

public abstract class DomainException(string message) : Exception(message);

/// <summary>The input itself is wrong.</summary>
public sealed class InvalidInputException(string message) : DomainException(message);

/// <summary>The user is known but may not do this.</summary>
public sealed class ForbiddenActionException(string message) : DomainException(message);

/// <summary>The action is valid in general, but not in the current state.</summary>
public sealed class StateConflictException(string message) : DomainException(message);

public sealed class EntityNotFoundException(string message) : DomainException(message);
