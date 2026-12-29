using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Tests.Unit;

[Trait("Size", "Small")]
public sealed class DraftValidationTests
{
    private readonly TestWorld _world = new();

    [Fact(DisplayName = "When the manager is away, the backup approves")]
    public async Task AwayManagerIsReplacedByBackup()
    {
        Quote quote = await _world.ReceiveAndCheckAsync(TestWorld.Draft(customer: TestWorld.CentralCustomer, discount: 20m));
        Assert.Equal(TestWorld.BackupDirector, quote.ApproverId);
    }

    [Fact(DisplayName = "The same request sent twice is marked as a duplicate")]
    public async Task RepeatedRequestIsDuplicate()
    {
        await _world.ReceiveAsync(TestWorld.Draft("DQ-1"));
        Quote second = await _world.ReceiveAndCheckAsync(TestWorld.Draft("DQ-2", minutesLater: 30));

        Assert.Equal(QuoteStatus.Duplicate, second.Status);
        Assert.Equal("DQ-1", second.DuplicateOf?.Value);
        Assert.Empty(second.Steps);
    }

    [Fact(DisplayName = "An older draft that arrives late is still a duplicate")]
    public async Task LateArrivalIsDuplicate()
    {
        await _world.ReceiveAndCheckAsync(TestWorld.Draft("DQ-2", minutesLater: 30));
        Quote late = await _world.ReceiveAndCheckAsync(TestWorld.Draft("DQ-1"));
        Assert.Equal("DQ-2", late.DuplicateOf?.Value);
    }

    [Fact(DisplayName = "The same request after 24 hours is not a duplicate")]
    public async Task RequestAfterADayIsNotDuplicate()
    {
        await _world.ReceiveAsync(TestWorld.Draft("DQ-1"));
        Quote second = await _world.ReceiveAndCheckAsync(TestWorld.Draft("DQ-2", minutesLater: (24 * 60) + 1));
        Assert.Equal(QuoteStatus.SpecialistReview, second.Status);
    }

    [Fact(DisplayName = "A 12% discount plus a contract price can exceed 15%")]
    public async Task ContractPriceCountsTowardsDiscount()
    {
        AddContract(9m, validTo: new DateOnly(2026, 12, 31));
        Quote quote = await _world.ReceiveAndCheckAsync(TestWorld.Draft(discount: 12m));

        Assert.Equal(20.8m, quote.EffectiveDiscountPct);
        Assert.Equal(TestWorld.WestManager, quote.ApproverId);
    }

    [Fact(DisplayName = "An expired contract uses the list price and raises a flag")]
    public async Task ExpiredContractUsesListPrice()
    {
        AddContract(9m, validTo: new DateOnly(2026, 10, 11));
        Quote quote = await _world.ReceiveAndCheckAsync(TestWorld.Draft(discount: 0m));

        Assert.Equal(100m, quote.NetTotal);
        AssertFlag(quote, FlagKind.ExpiredContract, 1);
    }

    [Theory(DisplayName = "Confidence below 0.85 raises a flag")]
    [InlineData(0.84, true)]
    [InlineData(0.85, false)]
    public async Task LowConfidenceIsFlagged(double confidence, bool isFlagged)
    {
        Quote quote = await _world.ReceiveAndCheckAsync(TestWorld.Draft(confidence: (decimal)confidence));
        Assert.Equal(isFlagged, quote.Flags.Any(flag => flag.Kind == FlagKind.LowConfidence));
    }

    [Fact(DisplayName = "Parts missing from the stock service raise a flag")]
    public async Task MissingPartIsFlagged()
    {
        _world.Stock.Readings.Clear();
        AssertFlag(await _world.ReceiveAndCheckAsync(TestWorld.Draft()), FlagKind.PartNotInStockApi, 1);
    }

    [Fact(DisplayName = "Parts out of stock everywhere raise a flag")]
    public async Task OutOfStockIsFlagged()
    {
        _world.Stock.Readings[TestWorld.Bearing] = StockReading.Found(0, TestWorld.PolicyNow);
        Quote quote = await _world.ReceiveAndCheckAsync(TestWorld.Draft());
        AssertFlag(quote, FlagKind.OutOfStock, 1);
        Assert.Single(quote.Flags);
    }

    [Fact(DisplayName = "Asking for more than the total stock raises a flag")]
    public async Task NotEnoughStockIsFlagged()
    {
        _world.Stock.Readings[TestWorld.Bearing] = StockReading.Found(9, TestWorld.PolicyNow);
        AssertFlag(await _world.ReceiveAndCheckAsync(TestWorld.Draft()), FlagKind.InsufficientStock, 1);
    }

    [Theory(DisplayName = "Stock readings older than 24 hours raise a flag")]
    [InlineData(24, false)]
    [InlineData(25, true)]
    public async Task OldStockIsFlagged(int hours, bool isFlagged)
    {
        _world.Stock.Readings[TestWorld.Bearing] = StockReading.Found(500, TestWorld.PolicyNow.AddHours(-hours));
        Quote quote = await _world.ReceiveAndCheckAsync(TestWorld.Draft());
        Assert.Equal(isFlagged, quote.Flags.Any(flag => flag.Kind == FlagKind.StaleStock));
    }

    [Theory(DisplayName = "Price data older than 36 hours raises a flag")]
    [InlineData(36, false)]
    [InlineData(37, true)]
    public async Task OldPricesAreFlagged(int hours, bool isFlagged)
    {
        _world.Catalog.ExportedAt = TestWorld.PolicyNow.AddHours(-hours);
        Quote quote = await _world.ReceiveAndCheckAsync(TestWorld.Draft());
        Assert.Equal(isFlagged, quote.Flags.Any(flag => flag.Kind == FlagKind.StalePricing));
    }

    [Fact(DisplayName = "If the stock service is down, the quote is flagged, not blocked")]
    public async Task StockOutageDoesNotBlock()
    {
        _world.Stock.IsDown = true;
        Quote quote = await _world.ReceiveAndCheckAsync(TestWorld.Draft());

        Assert.Equal(QuoteStatus.SpecialistReview, quote.Status);
        AssertFlag(quote, FlagKind.StockUnavailable, null);
    }

    private void AddContract(decimal price, DateOnly validTo) =>
        _world.Catalog.Contracts.Add(new ContractPrice(
            TestWorld.WestCustomer, TestWorld.Bearing, price, new DateOnly(2026, 1, 1), validTo));

    private static void AssertFlag(Quote quote, FlagKind kind, int? line) =>
        Assert.Contains(quote.Flags, flag => flag.Kind == kind && flag.Line == line);
}
