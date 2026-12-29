using Ridgeline.Domain.Common;

namespace Ridgeline.Domain.Quotes;

public sealed record DraftLine(
    int Line, PartNumber PartNumber, string Description, int Quantity, string Unit, decimal ExtractionConfidence);
