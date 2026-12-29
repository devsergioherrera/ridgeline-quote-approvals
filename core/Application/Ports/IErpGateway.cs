namespace Ridgeline.Application.Ports;

/// <summary>Read-only on purpose: there is no way to write to SAP through this port.</summary>
public interface IErpGateway
{
    Task<ErpSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken);
}
