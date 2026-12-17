using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CarRental.Infrastructure.Persistence;

/// <summary>Lets the EF Core command-line tools create migrations without starting the API.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CarRentalDbContext>
{
    public CarRentalDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__CarRental")
            ?? "Host=localhost;Port=5432;Database=car_rental;Username=car_rental;Password=car_rental";

        var options = new DbContextOptionsBuilder<CarRentalDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new CarRentalDbContext(options);
    }
}
