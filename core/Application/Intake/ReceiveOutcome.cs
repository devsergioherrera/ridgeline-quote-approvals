namespace Ridgeline.Application.Intake;

public enum ReceiveOutcome
{
    Created,

    /// <summary>The same draft was sent again. Nothing changed.</summary>
    AlreadyReceived,

    /// <summary>The draft id exists with different content.</summary>
    Conflict,

    Invalid,
}
