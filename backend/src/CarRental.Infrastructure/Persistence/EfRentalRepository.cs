using CarRental.Application;
using CarRental.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CarRental.Infrastructure.Persistence;

public sealed class EfRentalRepository(CarRentalDbContext db) : IRentalRepository
{
    public Task<Rental?> GetAsync(string bookingNumber, CancellationToken cancellationToken = default) =>
        db.Rentals.FirstOrDefaultAsync(r => r.BookingNumber == bookingNumber, cancellationToken);

    public Task<Rental?> FindActiveByRegistrationNumberAsync(
        string registrationNumber, CancellationToken cancellationToken = default) =>
        db.Rentals.AsNoTracking()
            .FirstOrDefaultAsync(
                r => r.RegistrationNumber == registrationNumber && r.ReturnedAt == null,
                cancellationToken);

    public async Task<IReadOnlyList<Rental>> ListAsync(
        RentalStatusFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.Rentals.AsNoTracking();
        query = filter switch
        {
            RentalStatusFilter.Active => query.Where(r => r.ReturnedAt == null),
            RentalStatusFilter.Returned => query.Where(r => r.ReturnedAt != null),
            _ => query,
        };

        return await query
            .OrderByDescending(r => r.DeliveredAt)
            .ThenBy(r => r.BookingNumber)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Rental rental, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rental);
        db.Rentals.Add(rental);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
        } pg)
        {
            // Another request registered the same booking or car between our check and our insert.
            db.Entry(rental).State = EntityState.Detached;
            throw pg.ConstraintName switch
            {
                CarRentalDbContext.PrimaryKeyName => new DuplicateBookingException(rental.BookingNumber),
                CarRentalDbContext.ActiveCarIndexName => new CarAlreadyRentedException(rental.RegistrationNumber),
                _ => ex,
            };
        }
    }

    public async Task UpdateAsync(Rental rental, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rental);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // The only update a rental gets is its return, so a lost race means it was
            // returned by someone else in the meantime.
            db.Entry(rental).State = EntityState.Detached;
            throw new RentalAlreadyReturnedException(rental.BookingNumber);
        }
    }
}
