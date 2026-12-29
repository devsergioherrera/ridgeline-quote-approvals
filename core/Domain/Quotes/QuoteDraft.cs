using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Ridgeline.Domain.Common;

namespace Ridgeline.Domain.Quotes;

public sealed record QuoteDraft(
    DraftId DraftId,
    string RfqId,
    CustomerId CustomerId,
    DateTimeOffset CreatedAt,
    UserId PreparedBy,
    decimal ProposedDiscountPct,
    IReadOnlyList<DraftLine> Lines)
{
    /// <summary>Identical for drafts with the same RFQ and the same lines, in any order.</summary>
    public string Fingerprint()
    {
        IEnumerable<string> lines = Lines
            .Select(line => string.Create(CultureInfo.InvariantCulture, $"{line.PartNumber}|{line.Quantity}|{line.Unit}"))
            .Order(StringComparer.Ordinal);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{RfqId}\n{string.Join('\n', lines)}"));
        return Convert.ToHexString(hash);
    }

    public void Validate()
    {
        Require(!string.IsNullOrWhiteSpace(DraftId.Value), "draft_id is required.");
        Require(!string.IsNullOrWhiteSpace(RfqId), "rfq_id is required.");
        Require(!string.IsNullOrWhiteSpace(CustomerId.Value), "customer_id is required.");
        Require(ProposedDiscountPct is >= 0m and <= 100m, "proposed_discount_pct must be between 0 and 100.");
        Require(Lines.Count > 0, "A draft needs at least one line.");
        Require(Lines.Select(line => line.Line).Distinct().Count() == Lines.Count, "Line numbers must be unique.");
        foreach (DraftLine line in Lines)
        {
            Require(!string.IsNullOrWhiteSpace(line.PartNumber.Value), $"Line {line.Line}: part_number is required.");
            Require(line.Quantity > 0, $"Line {line.Line}: quantity must be positive.");
            Require(line.ExtractionConfidence is >= 0m and <= 1m,
                $"Line {line.Line}: extraction_confidence must be between 0 and 1.");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidInputException(message);
        }
    }
}

public sealed record DraftLine(
    int Line, PartNumber PartNumber, string Description, int Quantity, string Unit, decimal ExtractionConfidence);
