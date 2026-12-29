using Ridgeline.Application.Decisions;
using Ridgeline.Application.Metrics;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Tests.Unit;

[Trait("Size", "Small")]
public sealed class DecisionTests
{
    private readonly TestWorld _world = new();

    [Fact(DisplayName = "The wrong manager cannot approve the quote")]
    public async Task WrongManagerIsRefused()
    {
        await _world.ReceiveAndCheckAsync(TestWorld.Draft(discount: 20m));
        await _world.ApproveAsync("DQ-1", TestWorld.Specialist);
        await _world.RunChecksAsync();

        await Assert.ThrowsAsync<ForbiddenActionException>(() => _world.ApproveAsync("DQ-1", TestWorld.Vp));
        Assert.Equal(QuoteStatus.AwaitingApprover, (await _world.FindAsync("DQ-1")).Status);
    }

    [Fact(DisplayName = "A manager cannot skip the specialist")]
    public async Task ManagerCannotSkipSpecialist()
    {
        await _world.ReceiveAndCheckAsync(TestWorld.Draft(discount: 20m));
        await Assert.ThrowsAsync<ForbiddenActionException>(() => _world.ApproveAsync("DQ-1", TestWorld.WestManager));
    }

    [Fact(DisplayName = "Open flags must be acknowledged before approving")]
    public async Task OpenFlagsBlockApproval()
    {
        await _world.ReceiveAndCheckAsync(TestWorld.Draft(confidence: 0.5m));

        await Assert.ThrowsAsync<StateConflictException>(() => _world.ApproveAsync("DQ-1", TestWorld.Specialist));
        Quote quote = await _world.ApproveAsync("DQ-1", TestWorld.Specialist, acknowledgeFlags: true);
        Assert.Equal(QuoteStatus.Approved, quote.Status);
    }

    [Fact(DisplayName = "Receiving the same draft twice saves it once")]
    public async Task SameDraftIsSavedOnce()
    {
        await _world.ReceiveAsync(TestWorld.Draft());
        await _world.ReceiveAsync(TestWorld.Draft());
        Assert.Equal(1, _world.Quotes.Count);
    }

    [Fact(DisplayName = "Approving twice changes nothing the second time")]
    public async Task RepeatedApprovalIsHarmless()
    {
        await _world.ReceiveAndCheckAsync(TestWorld.Draft());
        int entries = (await _world.ApproveAsync("DQ-1", TestWorld.Specialist)).AuditEntries.Count;
        Quote quote = await _world.ApproveAsync("DQ-1", TestWorld.Specialist);
        Assert.Equal(entries, quote.AuditEntries.Count);
    }

    [Fact(DisplayName = "A price change after signing sends the quote back to a specialist")]
    public async Task PriceChangeReturnsToSpecialist()
    {
        await _world.ReceiveAndCheckAsync(TestWorld.Draft(discount: 20m));
        await _world.ApproveAsync("DQ-1", TestWorld.Specialist);
        _world.Catalog.Products[0] = new Product(TestWorld.Bearing, "Bearing", "EA", 11m, true, null);
        await _world.RunChecksAsync();

        Quote quote = await _world.FindAsync("DQ-1");
        Assert.Equal(QuoteStatus.SpecialistReview, quote.Status);
        Assert.Contains(quote.Flags, flag => flag.Kind == FlagKind.PriceChanged && flag.IsOpen);
    }

    [Fact(DisplayName = "Accepted flags do not send the quote back again")]
    public async Task AcceptedFlagsDoNotLoop()
    {
        await _world.ReceiveAndCheckAsync(TestWorld.Draft(discount: 20m, confidence: 0.5m));
        await _world.ApproveAsync("DQ-1", TestWorld.Specialist, acknowledgeFlags: true);
        await _world.RunChecksAsync();
        Assert.Equal(QuoteStatus.AwaitingApprover, (await _world.FindAsync("DQ-1")).Status);
    }

    [Fact(DisplayName = "Bulk approval accepts clean quotes and refuses flagged ones")]
    public async Task BulkApprovalRefusesFlaggedQuotes()
    {
        await _world.ReceiveAndCheckAsync(TestWorld.Draft("DQ-1", "RFQ-1"));
        await _world.ReceiveAndCheckAsync(TestWorld.Draft("DQ-2", "RFQ-2", confidence: 0.5m));

        IReadOnlyList<BulkApprovalResult> results = await _world.ApproveManyAsync(TestWorld.Specialist, "DQ-1", "DQ-2", "DQ-9");
        Assert.Equal([true, false, false], results.Select(result => result.IsApproved));
    }

    [Fact(DisplayName = "Mean time counts from received to approved")]
    public async Task MeanTimeIsMeasured()
    {
        await _world.ReceiveAndCheckAsync(TestWorld.Draft("DQ-1", "RFQ-1"));
        await _world.ReceiveAndCheckAsync(TestWorld.Draft("DQ-2", "RFQ-2"));
        _world.Time.Advance(TimeSpan.FromMinutes(10));
        await _world.ApproveAsync("DQ-1", TestWorld.Specialist);
        _world.Time.Advance(TimeSpan.FromMinutes(20));
        await _world.ApproveAsync("DQ-2", TestWorld.Specialist);

        QuoteMetrics metrics = await _world.Metrics.CalculateAsync(null, null, CancellationToken.None);
        Assert.Equal(2, metrics.ReceivedCount);
        Assert.Equal(20 * 60, metrics.MeanSecondsToApproval);
    }
}
