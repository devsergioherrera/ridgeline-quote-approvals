using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ridgeline.Application.Ports;
using Ridgeline.Persistence.Repositories;

namespace Ridgeline.Persistence;

public static class PersistenceRegistration
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<RidgelineDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IQuoteRepository, EfQuoteRepository>();
        services.AddScoped<IQuoteTimingReader, EfQuoteRepository>();
        services.AddScoped<IRuleRepository, EfRuleRepository>();
        services.AddScoped<IUserRepository, EfUserRepository>();
        services.AddScoped<ICatalogRepository, EfCatalogRepository>();
        services.AddScoped<IAuditLog, EfAuditLog>();
        return services;
    }
}
