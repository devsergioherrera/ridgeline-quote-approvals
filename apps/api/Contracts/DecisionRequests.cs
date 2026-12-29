namespace Ridgeline.Api.Contracts;

/// <param name="AcknowledgedFlagIds">Ids of the open flags the specialist has reviewed and accepts.</param>
public sealed record ApproveRequest(string? Note = null, IReadOnlyList<long>? AcknowledgedFlagIds = null);

public sealed record RejectRequest(string Reason);

public sealed record BulkApproveRequest(IReadOnlyList<string> DraftIds, string? Note = null);
