using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Application.Intake;

public sealed record DraftLinePayload(
    int Line, string PartNumber, string Description, int Quantity, string Unit, decimal ExtractionConfidence)
{
    public DraftLine ToDraftLine() =>
        new(Line, new PartNumber(PartNumber.Trim()), Description, Quantity, Unit, ExtractionConfidence);
}
