using System.Text.Json;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Integrations.Drafts;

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
