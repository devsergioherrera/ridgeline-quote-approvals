namespace Ridgeline.Persistence;

/// <summary>One row per ERP export copied into this database.</summary>
public sealed class ErpExport
{
    public int Id { get; private set; }

    public required DateTimeOffset ExportedAt { get; init; }

    public required DateTimeOffset SyncedAt { get; init; }
}
