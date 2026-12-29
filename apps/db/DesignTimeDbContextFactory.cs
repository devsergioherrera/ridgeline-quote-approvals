using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ridgeline.Persistence;

/// <summary>Lets "dotnet ef" create migrations without starting the API.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<RidgelineDbContext>
{
    public RidgelineDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<RidgelineDbContext>().UseSqlite("Data Source=design-time.db").Options);
}
