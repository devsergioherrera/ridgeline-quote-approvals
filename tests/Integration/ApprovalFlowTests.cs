using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Tests.Integration;

public sealed class ApprovalFlowTests
{
    [Fact(DisplayName = "A draft passes both pipelines and waits for the backup manager")]
    [Trait("Size", "Small")]
    [Trait("Kind", "Integration")]
    public async Task LargeQuoteReachesTheBackupManager()
    {
        TestWorld world = new();
        await world.ReceiveAsync(TestWorld.Draft(
            customer: TestWorld.CentralCustomer, part: TestWorld.Motor, quantity: 40, discount: 5m));
        Assert.Equal(QuoteStatus.Received, (await world.FindAsync("DQ-1")).Status);

        await world.RunChecksAsync();
        Assert.Equal(QuoteStatus.SpecialistReview, (await world.FindAsync("DQ-1")).Status);

        await world.ApproveAsync("DQ-1", TestWorld.Specialist);
        await world.RunChecksAsync();

        Quote quote = await world.FindAsync("DQ-1");
        Assert.Equal(QuoteStatus.AwaitingApprover, quote.Status);
        Assert.Equal(38_000m, quote.NetTotal);
        Assert.Equal(TestWorld.BackupDirector, quote.Steps[^1].AssignedTo);
        Assert.Equal(
            [
                AuditAction.DraftReceived, AuditAction.Priced, AuditAction.StockChecked, AuditAction.RouteDecided,
                AuditAction.SentToSpecialist, AuditAction.SpecialistApproved, AuditAction.Priced, AuditAction.StockChecked,
                AuditAction.RouteDecided, AuditAction.ApproverAssigned,
            ],
            quote.AuditEntries.Select(entry => entry.Action));
    }
}
