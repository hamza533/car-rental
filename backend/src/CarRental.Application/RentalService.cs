using CarRental.Domain;

namespace CarRental.Application;

/// <summary>The two use cases from the specification, plus simple look-ups for the UI.</summary>
public sealed class RentalService(
    IRentalRepository repository,
    IPriceParametersProvider priceParameters,
    PriceCalculator calculator)
{
    public async Task<RentalDto> RegisterDeliveryAsync(
        RegisterDeliveryCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var category = CarCategoryParser.Parse(command.CarCategory);
        if (!calculator.Supports(category))
        {
            // Refuse at delivery rather than discover at return that the car cannot be priced.
            throw new UnknownCarCategoryException($"No pricing formula for category '{category}'.");
        }

        var rental = Rental.RegisterDelivery(
            command.BookingNumber,
            command.RegistrationNumber,
            command.CustomerId,
            category,
            command.DeliveredAt ?? throw new InvalidRentalDataException("Delivery time is required."),
            command.OdometerKm ?? throw new InvalidRentalDataException("Delivery odometer reading is required."),
            priceParameters.Current());

        if (await repository.GetAsync(rental.BookingNumber, cancellationToken) is not null)
        {
            throw new DuplicateBookingException(rental.BookingNumber);
        }

        if (await repository.FindActiveByRegistrationNumberAsync(rental.RegistrationNumber, cancellationToken)
            is not null)
        {
            throw new CarAlreadyRentedException(rental.RegistrationNumber);
        }

        await repository.AddAsync(rental, cancellationToken);
        return RentalDto.From(rental);
    }

    public async Task<RentalDto> RegisterReturnAsync(
        RegisterReturnCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.BookingNumber))
        {
            throw new InvalidRentalDataException("Booking number is required.");
        }

        var bookingNumber = command.BookingNumber.Trim();
        var rental = await repository.GetAsync(bookingNumber, cancellationToken)
            ?? throw new RentalNotFoundException(bookingNumber);

        rental.RegisterReturn(
            command.ReturnedAt ?? throw new InvalidRentalDataException("Return time is required."),
            command.OdometerKm ?? throw new InvalidRentalDataException("Return odometer reading is required."),
            calculator);

        await repository.UpdateAsync(rental, cancellationToken);
        return RentalDto.From(rental);
    }

    /// <summary>The price the return would give, without registering it.</summary>
    public async Task<ReturnQuoteDto> QuoteReturnAsync(
        RegisterReturnCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.BookingNumber))
        {
            throw new InvalidRentalDataException("Booking number is required.");
        }

        var bookingNumber = command.BookingNumber.Trim();
        var rental = await repository.GetAsync(bookingNumber, cancellationToken)
            ?? throw new RentalNotFoundException(bookingNumber);

        var quote = rental.QuoteReturn(
            command.ReturnedAt ?? throw new InvalidRentalDataException("Return time is required."),
            command.OdometerKm ?? throw new InvalidRentalDataException("Return odometer reading is required."),
            calculator);

        return new ReturnQuoteDto(rental.BookingNumber, quote.RentalDays, quote.DrivenKm, quote.Price);
    }

    public async Task<RentalDto> GetAsync(string bookingNumber, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bookingNumber);
        var rental = await repository.GetAsync(bookingNumber.Trim(), cancellationToken)
            ?? throw new RentalNotFoundException(bookingNumber);
        return RentalDto.From(rental);
    }

    public async Task<IReadOnlyList<RentalDto>> ListAsync(
        RentalStatusFilter filter, CancellationToken cancellationToken = default)
    {
        var rentals = await repository.ListAsync(filter, cancellationToken);
        return rentals.Select(RentalDto.From).ToList();
    }
}
