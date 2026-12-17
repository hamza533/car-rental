using CarRental.Domain;

namespace CarRental.Application;

/// <summary>
/// Storage for rentals. Each customer installation can plug in its own storage;
/// this solution ships a PostgreSQL implementation.
/// </summary>
public interface IRentalRepository
{
    Task<Rental?> GetAsync(string bookingNumber, CancellationToken cancellationToken = default);

    Task<Rental?> FindActiveByRegistrationNumberAsync(
        string registrationNumber, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Rental>> ListAsync(RentalStatusFilter filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores a new rental. Must throw <see cref="DuplicateBookingException"/> or
    /// <see cref="CarAlreadyRentedException"/> if a concurrent registration won the race.
    /// </summary>
    Task AddAsync(Rental rental, CancellationToken cancellationToken = default);

    /// <summary>Persists changes made to a rental loaded through this repository.</summary>
    Task UpdateAsync(Rental rental, CancellationToken cancellationToken = default);
}

/// <summary>Where the current base daily rate and base km price come from.</summary>
public interface IPriceParametersProvider
{
    PriceParameters Current();
}

public enum RentalStatusFilter
{
    All,
    Active,
    Returned,
}
