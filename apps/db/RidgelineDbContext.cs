using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Persistence;

public sealed class RidgelineDbContext(DbContextOptions<RidgelineDbContext> options) : DbContext(options)
{
    public DbSet<Quote> Quotes => Set<Quote>();

    public DbSet<Rule> Rules => Set<Rule>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ContractPrice> ContractPrices => Set<ContractPrice>();

    public DbSet<ErpExport> ErpExports => Set<ErpExport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RidgelineDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<DraftId>().HaveConversion<DraftIdConverter>();
        configuration.Properties<CustomerId>().HaveConversion<CustomerIdConverter>();
        configuration.Properties<PartNumber>().HaveConversion<PartNumberConverter>();
        configuration.Properties<UserId>().HaveConversion<UserIdConverter>();
        configuration.Properties<RuleId>().HaveConversion<RuleIdConverter>();
        configuration.Properties<DateTimeOffset>().HaveConversion<UtcConverter>();

        // Enums are stored by name, so a person can read the tables.
        configuration.Properties<QuoteStatus>().HaveConversion<string>();
        configuration.Properties<FlagKind>().HaveConversion<string>();
        configuration.Properties<StepKind>().HaveConversion<string>();
        configuration.Properties<Decision>().HaveConversion<string>();
        configuration.Properties<StockStatus>().HaveConversion<string>();
        configuration.Properties<PriceSource>().HaveConversion<string>();
        configuration.Properties<RuleKind>().HaveConversion<string>();
        configuration.Properties<Metric>().HaveConversion<string>();
        configuration.Properties<ComparisonOperator>().HaveConversion<string>();
        configuration.Properties<UserRole>().HaveConversion<string>();
        configuration.Properties<Region>().HaveConversion<string>();
        configuration.Properties<AuditAction>().HaveConversion<string>();
        configuration.Properties<AuditEntityType>().HaveConversion<string>();
    }
}

/// <summary>One row per ERP export copied into this database.</summary>
public sealed class ErpExport
{
    public int Id { get; private set; }

    public required DateTimeOffset ExportedAt { get; init; }

    public required DateTimeOffset SyncedAt { get; init; }
}

public sealed class DraftIdConverter() : ValueConverter<DraftId, string>(id => id.Value, value => new DraftId(value));

public sealed class CustomerIdConverter() : ValueConverter<CustomerId, string>(id => id.Value, value => new CustomerId(value));

public sealed class PartNumberConverter() : ValueConverter<PartNumber, string>(id => id.Value, value => new PartNumber(value));

public sealed class UserIdConverter() : ValueConverter<UserId, string>(id => id.Value, value => new UserId(value));

public sealed class RuleIdConverter() : ValueConverter<RuleId, int>(id => id.Value, value => new RuleId(value));

/// <summary>SQLite cannot sort or compare DateTimeOffset, so times are stored as UTC.</summary>
public sealed class UtcConverter() : ValueConverter<DateTimeOffset, DateTime>(
    value => value.UtcDateTime, value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)));

/// <summary>Lets "dotnet ef" create migrations without starting the API.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<RidgelineDbContext>
{
    public RidgelineDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<RidgelineDbContext>().UseSqlite("Data Source=design-time.db").Options);
}
