using Ridgeline.Application.Checks;
using Ridgeline.Application.Decisions;
using Ridgeline.Application.Intake;
using Ridgeline.Application.Metrics;
using Ridgeline.Application.Pipelines;
using Ridgeline.Application.Pipelines.Steps;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Users;
using Ridgeline.Tests.Fakes;

namespace Ridgeline.Tests;

/// <summary>The real pipelines and rules, with in-memory adapters around them.</summary>
public sealed class TestWorld
{
    public static readonly DateTimeOffset PolicyNow = new(2026, 10, 12, 9, 30, 0, TimeSpan.FromHours(-5));
    public static readonly PartNumber Bearing = new("BEARING");
    public static readonly PartNumber Motor = new("MOTOR");
    public static readonly CustomerId WestCustomer = new("WEST");
    public static readonly CustomerId CentralCustomer = new("CENTRAL");
    public static readonly UserId Specialist = new("S01");
    public static readonly UserId WestManager = new("U01");
    public static readonly UserId BackupDirector = new("U04");
    public static readonly UserId Vp = new("U05");

    private readonly DraftIntakeService _intake;
    private readonly QuoteCheckService _checks;
    private readonly QuoteDecisionService _decisions;

    public TestWorld()
    {
        InMemoryUsers users = new(
        [
            new User(Specialist, "Specialist", UserRole.QuoteSpecialist, Region.All, null, null, null),
            new User(WestManager, "West manager", UserRole.RegionalManager, Region.West, BackupDirector, null, null),
            new User(new UserId("U02"), "Central manager, away", UserRole.RegionalManager, Region.Central, BackupDirector,
                new DateOnly(2026, 10, 12), new DateOnly(2026, 10, 16)),
            new User(BackupDirector, "Director", UserRole.SalesOperationsDirector, Region.All, Vp, null, null),
            new User(Vp, "VP", UserRole.VpSales, Region.All, null, null, null),
        ]);

        Catalog.Customers.Add(new Customer(WestCustomer, "West", Region.West, "standard"));
        Catalog.Customers.Add(new Customer(CentralCustomer, "Central", Region.Central, "contract"));
        Catalog.Products.Add(new Product(Bearing, "Bearing", "EA", 10m, true, null));
        Catalog.Products.Add(new Product(Motor, "Motor", "EA", 1_000m, true, null));
        Catalog.ExportedAt = PolicyNow.AddHours(-31.5);
        Stock.Readings[Bearing] = StockReading.Found(500, PolicyNow.AddHours(-1.5));
        Stock.Readings[Motor] = StockReading.Found(500, PolicyNow.AddHours(-1.5));

        InMemoryRules rules = new();
        FakeUnitOfWork unitOfWork = new();
        FakeSignal signal = new();
        PriceLinesStep priceLines = new(Catalog);
        CheckStockStep checkStock = new(Stock);
        RaiseRuleFlagsStep raiseFlags = new(Catalog);
        DecideRouteStep decideRoute = new(users);

        _intake = new DraftIntakeService(Quotes, signal, Time);
        _decisions = new QuoteDecisionService(Quotes, users, unitOfWork, signal, Time);
        _checks = new QuoteCheckService(Quotes, rules, unitOfWork, new FakePolicyClock(PolicyNow), Time,
            new DraftReceivedPipeline(new DetectDuplicateStep(Quotes), priceLines, checkStock, raiseFlags, decideRoute,
                new SendToSpecialistStep()),
            new ApproverRequiredPipeline(priceLines, checkStock, raiseFlags, decideRoute, new AssignApproverStep()));
    }

    public InMemoryCatalog Catalog { get; } = new();

    public FakeStock Stock { get; } = new();

    public InMemoryQuotes Quotes { get; } = new();

    public ManualTime Time { get; } = new(new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero));

    public QuoteMetricsService Metrics => new(Quotes);

    public static QuoteDraft Draft(
        string id = "DQ-1", string rfq = "RFQ-1", CustomerId? customer = null, decimal discount = 5m,
        PartNumber? part = null, int quantity = 10, decimal confidence = 0.97m, int minutesLater = 0) =>
        new(new DraftId(id), rfq, customer ?? WestCustomer, PolicyNow.AddHours(-1).AddMinutes(minutesLater), Specialist,
            discount, [new DraftLine(1, part ?? Bearing, "Part", quantity, "EA", confidence)]);

    public Task<ReceiveResult> ReceiveAsync(QuoteDraft draft) => _intake.ReceiveAsync(draft, null, CancellationToken.None);

    /// <summary>Does what the background worker does: finds work by status and runs it.</summary>
    public async Task RunChecksAsync()
    {
        foreach (DraftId draftId in await Quotes.ListNeedingCheckAsync(CancellationToken.None))
        {
            await _checks.CheckAsync(draftId, CancellationToken.None);
        }
    }

    public async Task<Quote> ReceiveAndCheckAsync(QuoteDraft draft)
    {
        await ReceiveAsync(draft);
        await RunChecksAsync();
        return await FindAsync(draft.DraftId.Value);
    }

    public Task<Quote> ApproveAsync(string draftId, UserId userId, bool acknowledgeFlags = false) =>
        // Flags that were never saved to a database all have the id 0.
        _decisions.ApproveAsync(new DraftId(draftId), userId, null,
            acknowledgeFlags ? new HashSet<long> { 0 } : [], CancellationToken.None);

    public Task<IReadOnlyList<BulkApprovalResult>> ApproveManyAsync(UserId userId, params string[] draftIds) =>
        _decisions.ApproveManyAsync([.. draftIds.Select(id => new DraftId(id))], userId, null, CancellationToken.None);

    public async Task<Quote> FindAsync(string draftId) =>
        await Quotes.FindAsync(new DraftId(draftId), CancellationToken.None)
        ?? throw new InvalidOperationException($"{draftId} was not saved.");
}
