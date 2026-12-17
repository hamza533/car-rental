namespace CarRental.Domain;

/// <summary>
/// One car handed out to one customer, identified by its booking number.
/// Created when the car is delivered; closed and priced when it is returned.
/// </summary>
public sealed class Rental
{
    public const int MaxBookingNumberLength = 50;
    public const int MaxRegistrationNumberLength = 20;
    public const int MaxCustomerIdLength = 50;

    // Used by the persistence layer when loading a rental.
    private Rental()
    {
    }

    public string BookingNumber { get; private set; } = string.Empty;

    public string RegistrationNumber { get; private set; } = string.Empty;

    public string CustomerId { get; private set; } = string.Empty;

    public CarCategory CarCategory { get; private set; }

    public DateTimeOffset DeliveredAt { get; private set; }

    public int DeliveryOdometerKm { get; private set; }

    /// <summary>Base daily rate in force when the car was handed out.</summary>
    public decimal BaseDailyRate { get; private set; }

    /// <summary>Base km price in force when the car was handed out.</summary>
    public decimal BaseKmPrice { get; private set; }

    public DateTimeOffset? ReturnedAt { get; private set; }

    public int? ReturnOdometerKm { get; private set; }

    public decimal? Price { get; private set; }

    public bool IsActive => ReturnedAt is null;

    public PriceParameters PriceParameters => new(BaseDailyRate, BaseKmPrice);

    public int? RentalDays => ReturnedAt is { } returnedAt
        ? RentalPeriod.CountDays(DeliveredAt, returnedAt)
        : null;

    public int? DrivenKm => ReturnOdometerKm - DeliveryOdometerKm;

    /// <summary>Use case "Registration of car delivery".</summary>
    public static Rental RegisterDelivery(
        string? bookingNumber,
        string? registrationNumber,
        string? customerId,
        CarCategory carCategory,
        DateTimeOffset deliveredAt,
        int odometerKm,
        PriceParameters priceParameters)
    {
        ArgumentNullException.ThrowIfNull(priceParameters);

        if (!Enum.IsDefined(carCategory))
        {
            throw new UnknownCarCategoryException($"Unknown car category '{carCategory}'.");
        }

        return new Rental
        {
            BookingNumber = RequireText(bookingNumber, "Booking number", MaxBookingNumberLength),
            RegistrationNumber = NormalizeRegistrationNumber(registrationNumber),
            CustomerId = RequireText(customerId, "Customer id", MaxCustomerIdLength),
            CarCategory = carCategory,
            DeliveredAt = RequireTime(deliveredAt, "Delivery time"),
            DeliveryOdometerKm = RequireOdometer(odometerKm, "Delivery odometer reading"),
            // The rates are captured now so that a price change during the rental does not
            // change the price the customer accepted when collecting the car.
            BaseDailyRate = priceParameters.BaseDailyRate,
            BaseKmPrice = priceParameters.BaseKmPrice,
        };
    }

    /// <summary>Use case "Registration of returned car". Closes the rental and returns its price.</summary>
    public decimal RegisterReturn(DateTimeOffset returnedAt, int odometerKm, PriceCalculator calculator)
    {
        var quote = QuoteReturn(returnedAt, odometerKm, calculator);

        ReturnedAt = quote.ReturnedAt;
        ReturnOdometerKm = odometerKm;
        Price = quote.Price;
        return quote.Price;
    }

    /// <summary>
    /// What the rental would cost if returned now with these values, applying the same rules as
    /// <see cref="RegisterReturn"/>, without changing the rental. Lets a clerk check the price first.
    /// </summary>
    public ReturnQuote QuoteReturn(DateTimeOffset returnedAt, int odometerKm, PriceCalculator calculator)
    {
        ArgumentNullException.ThrowIfNull(calculator);

        if (!IsActive)
        {
            throw new RentalAlreadyReturnedException(BookingNumber);
        }

        returnedAt = RequireTime(returnedAt, "Return time");
        RequireOdometer(odometerKm, "Return odometer reading");

        if (returnedAt < DeliveredAt)
        {
            throw new InvalidReturnException("Return time cannot be before delivery time.");
        }

        if (odometerKm < DeliveryOdometerKm)
        {
            throw new InvalidReturnException(
                $"Return odometer reading ({odometerKm} km) is lower than at delivery ({DeliveryOdometerKm} km).");
        }

        var days = RentalPeriod.CountDays(DeliveredAt, returnedAt);
        var km = odometerKm - DeliveryOdometerKm;
        return new ReturnQuote(returnedAt, days, km, calculator.Calculate(CarCategory, days, km, PriceParameters));
    }

    /// <summary>"abc 123" and "ABC123" are the same car.</summary>
    public static string NormalizeRegistrationNumber(string? registrationNumber)
    {
        var compact = new string((registrationNumber ?? string.Empty)
            .Where(c => !char.IsWhiteSpace(c))
            .ToArray())
            .ToUpperInvariant();
        return RequireText(compact, "Registration number", MaxRegistrationNumberLength);
    }

    private static string RequireText(string? value, string name, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidRentalDataException($"{name} is required.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new InvalidRentalDataException($"{name} cannot be longer than {maxLength} characters.");
        }

        return trimmed;
    }

    private static int RequireOdometer(int value, string name) =>
        value >= 0 ? value : throw new InvalidRentalDataException($"{name} cannot be negative.");

    private static DateTimeOffset RequireTime(DateTimeOffset value, string name) =>
        value != default
            ? value.ToUniversalTime()
            : throw new InvalidRentalDataException($"{name} is required.");
}

/// <summary>The price a rental would get for a given return time and odometer reading.</summary>
public sealed record ReturnQuote(DateTimeOffset ReturnedAt, int RentalDays, int DrivenKm, decimal Price);
