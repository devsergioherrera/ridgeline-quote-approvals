using Microsoft.EntityFrameworkCore;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;
using Ridgeline.Persistence.Converters;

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
