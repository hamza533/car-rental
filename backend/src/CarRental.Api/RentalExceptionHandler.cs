using CarRental.Domain;
using Microsoft.AspNetCore.Diagnostics;

namespace CarRental.Api;

/// <summary>Turns business-rule violations into RFC 7807 problem responses.</summary>
internal sealed class RentalExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not RentalException rentalException)
        {
            return false;
        }

        var (status, title) = rentalException switch
        {
            RentalNotFoundException => (StatusCodes.Status404NotFound, "Rental not found"),
            DuplicateBookingException or CarAlreadyRentedException or RentalAlreadyReturnedException =>
                (StatusCodes.Status409Conflict, "Conflict with an existing rental"),
            // Rates come from configuration, so this is a server-side problem, not the caller's.
            InvalidPriceParametersException =>
                (StatusCodes.Status500InternalServerError, "Pricing configuration is invalid"),
            _ => (StatusCodes.Status400BadRequest, "Invalid rental data"),
        };

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = status,
                Title = title,
                Detail = rentalException.Message,
                Extensions = { ["code"] = rentalException.GetType().Name.Replace("Exception", string.Empty, StringComparison.Ordinal) },
            },
        });
    }
}
