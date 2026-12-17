using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CarRental.Application;
using CarRental.Domain;
using CarRental.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests;

[Collection(ApiCollection.Name)]
public class RentalApiTests(ApiFactory factory)
{
    private static readonly DateTimeOffset DeliveredAt = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly HttpClient _client = factory.CreateClerkClient();

    // The database is shared by all tests, so every test uses its own booking and registration numbers.
    private static string NewId(string prefix) => $"{prefix}-{Guid.NewGuid().ToString("N")[..10]}".ToUpperInvariant();

    private Task<HttpResponseMessage> Deliver(
        string booking, string registration, string category = "Combi", int odometer = 12_000, DateTimeOffset? at = null) =>
        _client.PostAsJsonAsync("/api/deliveries", new
        {
            bookingNumber = booking,
            registrationNumber = registration,
            customerId = "19850312-1234",
            carCategory = category,
            deliveredAt = at ?? DeliveredAt,
            odometerKm = odometer,
        });

    private Task<HttpResponseMessage> Return(string booking, double days = 3, int odometer = 12_200) =>
        _client.PostAsJsonAsync("/api/returns", new
        {
            bookingNumber = booking,
            returnedAt = DeliveredAt.AddDays(days),
            odometerKm = odometer,
        });

    private static async Task<RentalDto> ReadRental(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<RentalDto>(ApiFactory.Json))!;

    private static async Task<string?> ReadErrorCode(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return problem.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    [Theory]
    [InlineData("SmallCar", 1500.00)]
    [InlineData("Combi", 2450.00)]
    [InlineData("Truck", 3000.00)]
    public async Task Delivery_and_return_calculate_the_price_for_each_category(string category, decimal expected)
    {
        var booking = NewId("B");

        var delivery = await Deliver(booking, NewId("R"), category);
        Assert.Equal(HttpStatusCode.Created, delivery.StatusCode);
        Assert.Equal($"/api/rentals/{booking}", delivery.Headers.Location?.OriginalString);

        var response = await Return(booking, days: 3, odometer: 12_200);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var receipt = await ReadRental(response);
        Assert.Equal(expected, receipt.Price);
        Assert.Equal(3, receipt.RentalDays);
        Assert.Equal(200, receipt.DrivenKm);
        Assert.Equal("Returned", receipt.Status);
    }

    [Fact]
    public async Task Rental_is_persisted_in_postgres_with_the_rates_from_delivery()
    {
        var booking = NewId("B");
        await Deliver(booking, NewId("R"), "Truck");
        await Return(booking, days: 1.5, odometer: 12_050);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CarRentalDbContext>();
        var stored = await db.Rentals.AsNoTracking().SingleAsync(r => r.BookingNumber == booking);

        Assert.Equal(CarCategory.Truck, stored.CarCategory);
        Assert.Equal(ApiFactory.BaseDailyRate, stored.BaseDailyRate);
        Assert.Equal(ApiFactory.BaseKmPrice, stored.BaseKmPrice);
        Assert.Equal(DeliveredAt, stored.DeliveredAt);
        Assert.Equal(DeliveredAt.AddDays(1.5), stored.ReturnedAt);
        Assert.Equal(12_050, stored.ReturnOdometerKm);
        // 500 * 2 * 1.5 + 2.5 * 50 * 1.5 = 1500 + 187.5
        Assert.Equal(1687.50m, stored.Price);
    }

    [Fact]
    public async Task Get_returns_the_rental()
    {
        var booking = NewId("B");
        var registration = NewId("R");
        await Deliver(booking, registration);

        var response = await _client.GetAsync($"/api/rentals/{booking}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rental = await ReadRental(response);
        Assert.Equal(registration, rental.RegistrationNumber);
        Assert.Equal("Active", rental.Status);
        Assert.Null(rental.Price);
    }

    [Fact]
    public async Task Duplicate_booking_number_gives_409()
    {
        var booking = NewId("B");
        await Deliver(booking, NewId("R"));

        var response = await Deliver(booking, NewId("R"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("DuplicateBooking", await ReadErrorCode(response));
    }

    [Fact]
    public async Task Car_already_out_gives_409()
    {
        var registration = NewId("R");
        await Deliver(NewId("B"), registration);

        var response = await Deliver(NewId("B"), registration.ToLowerInvariant());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("CarAlreadyRented", await ReadErrorCode(response));
    }

    [Fact]
    public async Task Simultaneous_deliveries_of_the_same_car_let_exactly_one_through()
    {
        var registration = NewId("R");

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => Deliver(NewId("B"), registration)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.All(
            responses.Where(r => r.StatusCode != HttpStatusCode.Created),
            r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
    }

    [Fact]
    public async Task Simultaneous_returns_of_the_same_rental_price_it_once()
    {
        var booking = NewId("B");
        await Deliver(booking, NewId("R"));

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Return(booking)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.All(
            responses.Where(r => r.StatusCode != HttpStatusCode.OK),
            r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
    }

    [Fact]
    public async Task Car_can_be_delivered_again_after_return()
    {
        var registration = NewId("R");
        var first = NewId("B");
        await Deliver(first, registration);
        await Return(first, days: 1, odometer: 12_100);

        var response = await Deliver(NewId("B"), registration, odometer: 12_100, at: DeliveredAt.AddDays(2));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Return_of_unknown_booking_gives_404()
    {
        var response = await Return(NewId("NOPE"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("RentalNotFound", await ReadErrorCode(response));
    }

    [Fact]
    public async Task Second_return_gives_409()
    {
        var booking = NewId("B");
        await Deliver(booking, NewId("R"));
        await Return(booking);

        var response = await Return(booking);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("RentalAlreadyReturned", await ReadErrorCode(response));
    }

    [Fact]
    public async Task Return_with_lower_odometer_gives_400_and_keeps_the_rental_active()
    {
        var booking = NewId("B");
        await Deliver(booking, NewId("R"), odometer: 12_000);

        var response = await Return(booking, odometer: 11_000);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("InvalidReturn", await ReadErrorCode(response));
        var rental = await ReadRental(await _client.GetAsync($"/api/rentals/{booking}"));
        Assert.Equal("Active", rental.Status);
    }

    [Fact]
    public async Task Unknown_category_gives_400()
    {
        var response = await Deliver(NewId("B"), NewId("R"), category: "Motorbike");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("UnknownCarCategory", await ReadErrorCode(response));
    }

    [Fact]
    public async Task Missing_fields_give_400()
    {
        var response = await _client.PostAsJsonAsync("/api/deliveries", new { bookingNumber = NewId("B") });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("InvalidRentalData", await ReadErrorCode(response));
    }

    [Fact]
    public async Task List_filters_by_status()
    {
        var active = NewId("B");
        var returned = NewId("B");
        await Deliver(active, NewId("R"));
        await Deliver(returned, NewId("R"));
        await Return(returned);

        var activeList = await _client.GetFromJsonAsync<List<RentalDto>>("/api/rentals?status=active", ApiFactory.Json);
        var returnedList = await _client.GetFromJsonAsync<List<RentalDto>>("/api/rentals?status=returned", ApiFactory.Json);

        Assert.Contains(activeList!, r => r.BookingNumber == active);
        Assert.DoesNotContain(activeList!, r => r.BookingNumber == returned);
        Assert.Contains(returnedList!, r => r.BookingNumber == returned);
        Assert.DoesNotContain(returnedList!, r => r.BookingNumber == active);
    }

    [Fact]
    public async Task Invalid_status_filter_gives_400()
    {
        var response = await _client.GetAsync("/api/rentals?status=lost");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Pricing_endpoint_shows_the_configured_rates()
    {
        using var pricing = JsonDocument.Parse(await _client.GetStringAsync("/api/pricing"));

        Assert.Equal(ApiFactory.BaseDailyRate, pricing.RootElement.GetProperty("baseDailyRate").GetDecimal());
        Assert.Equal(ApiFactory.BaseKmPrice, pricing.RootElement.GetProperty("baseKmPrice").GetDecimal());
        Assert.Equal(3, pricing.RootElement.GetProperty("formulas").GetArrayLength());
    }

    [Fact]
    public async Task Quote_returns_the_price_without_registering_the_return()
    {
        var booking = NewId("B");
        await Deliver(booking, NewId("R"), "Truck");

        var quote = await _client.PostAsJsonAsync("/api/returns/quote", new
        {
            bookingNumber = booking,
            returnedAt = DeliveredAt.AddDays(3),
            odometerKm = 12_200,
        });

        Assert.Equal(HttpStatusCode.OK, quote.StatusCode);
        using var body = JsonDocument.Parse(await quote.Content.ReadAsStringAsync());
        Assert.Equal(3000.00m, body.RootElement.GetProperty("price").GetDecimal());
        Assert.Equal("Active", (await _client.GetFromJsonAsync<RentalDto>($"/api/rentals/{booking}", ApiFactory.Json))!.Status);
    }
}
