using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CarRental.Infrastructure.Identity;

/// <summary>Lets the EF Core command-line tools create identity migrations without starting the API.</summary>
public sealed class AuthDesignTimeDbContextFactory : IDesignTimeDbContextFactory<AuthDbContext>
{
    public AuthDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__CarRental")
            ?? "Host=localhost;Port=5432;Database=car_rental;Username=car_rental;Password=car_rental";

        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", AuthDbContext.Schema))
            .Options;
        return new AuthDbContext(options);
    }
}
