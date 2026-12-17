namespace CarRental.Domain;

/// <summary>
/// Base class for every business-rule violation. Front ends catch this one type
/// and translate it into a user-facing message or HTTP status.
/// </summary>
public abstract class RentalException(string message) : Exception(message);

/// <summary>Input is missing or malformed (empty booking number, negative odometer, ...).</summary>
public sealed class InvalidRentalDataException(string message) : RentalException(message);

/// <summary>The price parameters (base daily rate / base km price) are not valid.</summary>
public sealed class InvalidPriceParametersException(string message) : RentalException(message);

/// <summary>No pricing formula exists for the requested car category.</summary>
public sealed class UnknownCarCategoryException(string message) : RentalException(message);

/// <summary>A rental with the same booking number is already registered.</summary>
public sealed class DuplicateBookingException(string bookingNumber)
    : RentalException($"Booking number '{bookingNumber}' is already registered.");

/// <summary>The car is already out on another rental that has not been returned.</summary>
public sealed class CarAlreadyRentedException(string registrationNumber)
    : RentalException($"Car '{registrationNumber}' is already out on an active rental.");

/// <summary>No rental exists for the given booking number.</summary>
public sealed class RentalNotFoundException(string bookingNumber)
    : RentalException($"No rental with booking number '{bookingNumber}'.");

/// <summary>The rental has already been returned and priced.</summary>
public sealed class RentalAlreadyReturnedException(string bookingNumber)
    : RentalException($"Rental '{bookingNumber}' has already been returned.");

/// <summary>Return data contradicts the delivery (time or odometer going backwards).</summary>
public sealed class InvalidReturnException(string message) : RentalException(message);
