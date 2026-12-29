using Ridgeline.Domain.Quotes;

namespace Ridgeline.Api.Contracts;

public sealed record ReviewFlagResponse(long Id, FlagKind Kind, int? Line, string Reason, bool IsOpen, string? ResolvedBy)
{
    public static ReviewFlagResponse From(ReviewFlag flag) =>
        new(flag.Id, flag.Kind, flag.Line, flag.Reason, flag.IsOpen, flag.ResolvedBy?.Value);
}
