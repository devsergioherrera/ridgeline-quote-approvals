using System.Text.Json;
using System.Text.Json.Serialization;
using Ridgeline.Application.Ports;
using Ridgeline.Application.UseCases;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Integrations;

/// <summary>Bulk intake: reads many drafts from one file.</summary>
public sealed class JsonFileDraftSource(DraftFileOptions options) : IDraftSource
{
    public async Task<IReadOnlyList<QuoteDraft>> ReadAllAsync(CancellationToken cancellationToken)
    {
        await using FileStream stream = File.OpenRead(options.SampleFile);
        DraftFile file = await JsonSerializer.DeserializeAsync<DraftFile>(stream, IntegrationJson.Options, cancellationToken)
            ?? throw new InvalidDataException($"{options.SampleFile} is empty.");
        return [.. file.Drafts.Select(draft => draft.ToDraft())];
    }
}

public sealed record DraftFile(IReadOnlyList<DraftPayload> Drafts);

public sealed class DraftFileOptions
{
    public required string SampleFile { get; init; }
}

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

public sealed class ResultFileOptions
{
    public required string OutputFile { get; init; }
}

public static class IntegrationJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };
}
