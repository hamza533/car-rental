using CarRental.Domain;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Infrastructure.Persistence;

public sealed class CarRentalDbContext(DbContextOptions<CarRentalDbContext> options) : DbContext(options)
{
    public const string PrimaryKeyName = "pk_rentals";
    public const string ActiveCarIndexName = "ux_rentals_active_car";

    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<Rental>(rental =>
        {
            rental.ToTable("rentals", table =>
            {
                table.HasCheckConstraint("ck_rentals_delivery_odometer", "delivery_odometer_km >= 0");
                table.HasCheckConstraint(
                    "ck_rentals_return_odometer",
                    "return_odometer_km IS NULL OR return_odometer_km >= delivery_odometer_km");
                table.HasCheckConstraint(
                    "ck_rentals_return_time", "returned_at IS NULL OR returned_at >= delivered_at");
                table.HasCheckConstraint(
                    "ck_rentals_rates", "base_daily_rate >= 0 AND base_km_price >= 0");
            });

            rental.HasKey(r => r.BookingNumber).HasName(PrimaryKeyName);

            rental.Property(r => r.BookingNumber)
                .HasColumnName("booking_number")
                .HasMaxLength(Rental.MaxBookingNumberLength);
            rental.Property(r => r.RegistrationNumber)
                .HasColumnName("registration_number")
                .HasMaxLength(Rental.MaxRegistrationNumberLength)
                .IsRequired();
            rental.Property(r => r.CustomerId)
                .HasColumnName("customer_id")
                .HasMaxLength(Rental.MaxCustomerIdLength)
                .IsRequired();
            rental.Property(r => r.CarCategory)
                .HasColumnName("car_category")
                .HasConversion<string>()
                .HasMaxLength(30);
            rental.Property(r => r.DeliveredAt).HasColumnName("delivered_at");
            rental.Property(r => r.DeliveryOdometerKm).HasColumnName("delivery_odometer_km");
            rental.Property(r => r.BaseDailyRate).HasColumnName("base_daily_rate").HasPrecision(12, 4);
            rental.Property(r => r.BaseKmPrice).HasColumnName("base_km_price").HasPrecision(12, 4);
            rental.Property(r => r.ReturnedAt).HasColumnName("returned_at");
            rental.Property(r => r.ReturnOdometerKm).HasColumnName("return_odometer_km");
            rental.Property(r => r.Price).HasColumnName("price").HasPrecision(14, 2);

            // Postgres' system column xmin works as a row version: if two clerks register the
            // return of the same rental at the same time, the second save fails instead of
            // silently overwriting the first.
            rental.Property<uint>("Version").IsRowVersion();

            // The database itself guarantees that a car is never out on two rentals at once,
            // even when two deliveries are registered at the same moment.
            rental.HasIndex(r => r.RegistrationNumber)
                .IsUnique()
                .HasFilter("returned_at IS NULL")
                .HasDatabaseName(ActiveCarIndexName);

            rental.HasIndex(r => r.DeliveredAt).HasDatabaseName("ix_rentals_delivered_at");

            rental.Ignore(r => r.IsActive);
            rental.Ignore(r => r.PriceParameters);
            rental.Ignore(r => r.RentalDays);
            rental.Ignore(r => r.DrivenKm);
        });
    }
}
