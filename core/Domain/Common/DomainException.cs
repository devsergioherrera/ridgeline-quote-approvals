namespace Ridgeline.Domain.Common;

public abstract class DomainException(string message) : Exception(message);

/// <summary>The input itself is wrong.</summary>
public sealed class InvalidInputException(string message) : DomainException(message);

/// <summary>The user is known but may not do this.</summary>
public sealed class ForbiddenActionException(string message) : DomainException(message);

/// <summary>The action is valid in general, but not in the current state.</summary>
public sealed class StateConflictException(string message) : DomainException(message);

public sealed class EntityNotFoundException(string message) : DomainException(message);
