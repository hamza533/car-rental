using CarRental.Application;
using CarRental.Domain;

namespace CarRental.UnitTests.Application;

/// <summary>Test double for <see cref="IRentalRepository"/>; shows that the use cases do not depend on a database.</summary>
internal sealed class InMemoryRentalRepository : IRentalRepository
{
    private readonly Dictionary<string, Rental> _rentals = [];

    public int UpdateCount { get; private set; }

    public Task<Rental?> GetAsync(string bookingNumber, CancellationToken cancellationToken = default) =>
        Task.FromResult(_rentals.GetValueOrDefault(bookingNumber));

    public Task<Rental?> FindActiveByRegistrationNumberAsync(
        string registrationNumber, CancellationToken cancellationToken = default) =>
        Task.FromResult(_rentals.Values.FirstOrDefault(r => r.IsActive && r.RegistrationNumber == registrationNumber));

    public Task<IReadOnlyList<Rental>> ListAsync(RentalStatusFilter filter, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Rental> result = _rentals.Values
            .Where(r => filter switch
            {
                RentalStatusFilter.Active => r.IsActive,
                RentalStatusFilter.Returned => !r.IsActive,
                _ => true,
            })
            .OrderByDescending(r => r.DeliveredAt)
            .ToList();
        return Task.FromResult(result);
    }

    public Task AddAsync(Rental rental, CancellationToken cancellationToken = default)
    {
        _rentals.Add(rental.BookingNumber, rental);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Rental rental, CancellationToken cancellationToken = default)
    {
        UpdateCount++;
        return Task.CompletedTask;
    }
}

internal sealed class ChangeablePriceParameters(PriceParameters initial) : IPriceParametersProvider
{
    public PriceParameters Rates { get; set; } = initial;

    public PriceParameters Current() => Rates;
}
