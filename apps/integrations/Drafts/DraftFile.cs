using Ridgeline.Application.Intake;

namespace Ridgeline.Integrations.Drafts;

public sealed record DraftFile(IReadOnlyList<DraftPayload> Drafts);
