using CarRental.Application;
using CarRental.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CarRental.Api;

public static class RentalEndpoints
{
    public static IEndpointRouteBuilder MapRentalEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").WithTags("Rentals").RequireAuthorization();

        api.MapPost("/deliveries", RegisterDelivery)
            .WithName("RegisterDelivery")
            .WithSummary("Registration of car delivery")
            .WithDescription("Registers that a car has been handed out to a customer.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        api.MapPost("/returns", RegisterReturn)
            .WithName("RegisterReturn")
            .WithSummary("Registration of returned car")
            .WithDescription("Registers that a car has been returned and calculates the rental price.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        api.MapPost("/returns/quote", QuoteReturn)
            .WithName("QuoteReturn")
            .WithSummary("Price preview for a return")
            .WithDescription("Calculates the price a return would give, with the same rules as registering it, without saving anything.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        api.MapGet("/rentals", ListRentals)
            .WithName("ListRentals")
            .WithSummary("List rentals, newest delivery first")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        api.MapGet("/rentals/{bookingNumber}", GetRental)
            .WithName("GetRental")
            .WithSummary("Get one rental by booking number")
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapGet("/pricing", GetPricing)
            .WithName("GetPricing")
            .WithSummary("Current rates and the formula used for each car category")
            .WithTags("Pricing");

        return app;
    }

    private static async Task<Created<RentalDto>> RegisterDelivery(
        RegisterDeliveryCommand command, RentalService service, CancellationToken cancellationToken)
    {
        var rental = await service.RegisterDeliveryAsync(command, cancellationToken);
        return TypedResults.Created($"/api/rentals/{Uri.EscapeDataString(rental.BookingNumber)}", rental);
    }

    private static async Task<Ok<RentalDto>> RegisterReturn(
        RegisterReturnCommand command, RentalService service, CancellationToken cancellationToken) =>
        TypedResults.Ok(await service.RegisterReturnAsync(command, cancellationToken));

    private static async Task<Ok<ReturnQuoteDto>> QuoteReturn(
        RegisterReturnCommand command, RentalService service, CancellationToken cancellationToken) =>
        TypedResults.Ok(await service.QuoteReturnAsync(command, cancellationToken));

    private static async Task<Results<Ok<IReadOnlyList<RentalDto>>, ProblemHttpResult>> ListRentals(
        RentalService service, CancellationToken cancellationToken, string? status = null)
    {
        if (!Enum.TryParse<RentalStatusFilter>(status ?? nameof(RentalStatusFilter.All), ignoreCase: true, out var filter)
            || !Enum.IsDefined(filter))
        {
            return TypedResults.Problem(
                detail: "status must be 'all', 'active' or 'returned'.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        return TypedResults.Ok(await service.ListAsync(filter, cancellationToken));
    }

    private static async Task<Ok<RentalDto>> GetRental(
        string bookingNumber, RentalService service, CancellationToken cancellationToken) =>
        TypedResults.Ok(await service.GetAsync(bookingNumber, cancellationToken));

    private static Ok<PricingDto> GetPricing(IPriceParametersProvider provider, PriceCalculator calculator)
    {
        var current = provider.Current();
        var formulas = calculator.Formulas
            .Select(f => new CategoryFormulaDto(f.Category, f.FormulaDescription))
            .ToArray();
        return TypedResults.Ok(new PricingDto(current.BaseDailyRate, current.BaseKmPrice, formulas));
    }
}

public sealed record PricingDto(decimal BaseDailyRate, decimal BaseKmPrice, IReadOnlyList<CategoryFormulaDto> Formulas);

public sealed record CategoryFormulaDto(CarCategory Category, string Formula);
