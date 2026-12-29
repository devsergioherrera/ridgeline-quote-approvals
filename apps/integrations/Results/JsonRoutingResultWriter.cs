using System.Text.Json;
using Ridgeline.Application.Ports;
using Ridgeline.Application.Results;

namespace Ridgeline.Integrations.Results;

public sealed class JsonRoutingResultWriter(ResultFileOptions options) : IRoutingResultWriter
{
    /// <summary>Writes to a temporary file first, so readers never see half a file.</summary>
    public async Task WriteAsync(IReadOnlyList<RoutingResult> results, CancellationToken cancellationToken)
    {
        string path = Path.GetFullPath(options.OutputFile);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = $"{path}.tmp";
        await File.WriteAllTextAsync(
            temporary, JsonSerializer.Serialize(results, IntegrationJson.Options) + Environment.NewLine, cancellationToken);
        File.Move(temporary, path, overwrite: true);
    }
}
