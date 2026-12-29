namespace Ridgeline.Api.Contracts;

/// <param name="FixedTime">The policy time to use, or null to return to the real time.</param>
public sealed record ChangeClockRequest(DateTimeOffset? FixedTime);

public sealed record ClockResponse(DateTimeOffset PolicyTime, bool IsFixed, DateTimeOffset RealTime);
