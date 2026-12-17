using CarRental.Application;
using CarRental.Domain;
using CarRental.Infrastructure.Identity;
using CarRental.Infrastructure.Persistence;
using CarRental.Infrastructure.Pricing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers the use cases with PostgreSQL storage and configuration-based rates.</summary>
    public static IServiceCollection AddCarRental(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<CarRentalDbContext>(options => options.UseNpgsql(connectionString));
        services.AddDbContext<AuthDbContext>(options => options.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", AuthDbContext.Schema)));
        services.AddScoped<IRentalRepository, EfRentalRepository>();
        services.AddSingleton<IPriceParametersProvider, ConfiguredPriceParametersProvider>();
        services.AddSingleton(PriceCalculator.Default);
        services.AddScoped<RentalService>();
        return services;
    }
}
