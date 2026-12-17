using CarRental.Domain;

namespace CarRental.Application;

/// <summary>Input for "Registration of car delivery".</summary>
public sealed record RegisterDeliveryCommand(
    string? BookingNumber,
    string? RegistrationNumber,
    string? CustomerId,
    string? CarCategory,
    DateTimeOffset? DeliveredAt,
    int? OdometerKm);

/// <summary>Input for "Registration of returned car".</summary>
public sealed record RegisterReturnCommand(
    string? BookingNumber,
    DateTimeOffset? ReturnedAt,
    int? OdometerKm);

/// <summary>A rental as shown to the outside world.</summary>
public sealed record RentalDto(
    string BookingNumber,
    string RegistrationNumber,
    string CustomerId,
    CarCategory CarCategory,
    DateTimeOffset DeliveredAt,
    int DeliveryOdometerKm,
    decimal BaseDailyRate,
    decimal BaseKmPrice,
    DateTimeOffset? ReturnedAt,
    int? ReturnOdometerKm,
    int? RentalDays,
    int? DrivenKm,
    decimal? Price,
    string Status)
{
    public static RentalDto From(Rental rental)
    {
        ArgumentNullException.ThrowIfNull(rental);
        return new RentalDto(
            rental.BookingNumber,
            rental.RegistrationNumber,
            rental.CustomerId,
            rental.CarCategory,
            rental.DeliveredAt,
            rental.DeliveryOdometerKm,
            rental.BaseDailyRate,
            rental.BaseKmPrice,
            rental.ReturnedAt,
            rental.ReturnOdometerKm,
            rental.RentalDays,
            rental.DrivenKm,
            rental.Price,
            rental.IsActive ? "Active" : "Returned");
    }
}

/// <summary>The price a return would give, shown before it is registered.</summary>
public sealed record ReturnQuoteDto(string BookingNumber, int RentalDays, int DrivenKm, decimal Price);
