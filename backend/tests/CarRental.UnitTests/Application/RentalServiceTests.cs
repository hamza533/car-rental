using CarRental.Application;
using CarRental.Domain;

namespace CarRental.UnitTests.Application;

public class RentalServiceTests
{
    private static readonly DateTimeOffset DeliveredAt = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly InMemoryRentalRepository _repository = new();
    private readonly ChangeablePriceParameters _rates = new(new PriceParameters(500m, 2.5m));
    private readonly RentalService _service;

    public RentalServiceTests()
    {
        _service = new RentalService(_repository, _rates, PriceCalculator.Default);
    }

    private static RegisterDeliveryCommand Delivery(
        string booking = "B-1001",
        string registration = "ABC123",
        string category = "Combi",
        int odometer = 12_000,
        DateTimeOffset? at = null) =>
        new(booking, registration, "19850312-1234", category, at ?? DeliveredAt, odometer);

    private static RegisterReturnCommand Return(string booking = "B-1001", double days = 3, int odometer = 12_200) =>
        new(booking, DeliveredAt.AddDays(days), odometer);

    [Theory]
    [InlineData("SmallCar", 1500.00)]
    [InlineData("Combi", 2450.00)]
    [InlineData("Truck", 3000.00)]
    public async Task Delivery_then_return_gives_the_price_for_the_category(string category, decimal expectedPrice)
    {
        await _service.RegisterDeliveryAsync(Delivery(category: category));

        var receipt = await _service.RegisterReturnAsync(Return(days: 3, odometer: 12_200));

        Assert.Equal(expectedPrice, receipt.Price);
        Assert.Equal(3, receipt.RentalDays);
        Assert.Equal(200, receipt.DrivenKm);
        Assert.Equal("Returned", receipt.Status);
    }

    [Fact]
    public async Task Delivery_is_stored_as_active_with_the_current_rates()
    {
        var result = await _service.RegisterDeliveryAsync(Delivery());

        Assert.Equal("Active", result.Status);
        Assert.Equal(500m, result.BaseDailyRate);
        Assert.Equal(2.5m, result.BaseKmPrice);
        var stored = await _repository.GetAsync("B-1001");
        Assert.NotNull(stored);
        Assert.True(stored.IsActive);
    }

    [Fact]
    public async Task Return_is_persisted()
    {
        await _service.RegisterDeliveryAsync(Delivery());

        await _service.RegisterReturnAsync(Return());

        Assert.Equal(1, _repository.UpdateCount);
    }

    [Fact]
    public async Task Rate_change_during_the_rental_does_not_affect_its_price()
    {
        await _service.RegisterDeliveryAsync(Delivery(category: "SmallCar"));
        _rates.Rates = new PriceParameters(900m, 9m);

        var receipt = await _service.RegisterReturnAsync(Return(days: 2));

        Assert.Equal(1000.00m, receipt.Price); // 500 * 2, not 900 * 2
    }

    [Fact]
    public async Task New_rates_apply_to_rentals_delivered_after_the_change()
    {
        _rates.Rates = new PriceParameters(900m, 9m);
        await _service.RegisterDeliveryAsync(Delivery(category: "SmallCar"));

        var receipt = await _service.RegisterReturnAsync(Return(days: 2));

        Assert.Equal(1800.00m, receipt.Price);
    }

    [Fact]
    public async Task Booking_number_must_be_unique()
    {
        await _service.RegisterDeliveryAsync(Delivery(booking: "B-1", registration: "AAA111"));

        await Assert.ThrowsAsync<DuplicateBookingException>(
            () => _service.RegisterDeliveryAsync(Delivery(booking: "B-1", registration: "BBB222")));
    }

    [Fact]
    public async Task Booking_number_stays_taken_after_the_rental_is_returned()
    {
        await _service.RegisterDeliveryAsync(Delivery(booking: "B-1"));
        await _service.RegisterReturnAsync(Return(booking: "B-1"));

        await Assert.ThrowsAsync<DuplicateBookingException>(
            () => _service.RegisterDeliveryAsync(Delivery(booking: "B-1")));
    }

    [Fact]
    public async Task A_car_cannot_be_on_two_active_rentals()
    {
        await _service.RegisterDeliveryAsync(Delivery(booking: "B-1", registration: "ABC123"));

        await Assert.ThrowsAsync<CarAlreadyRentedException>(
            () => _service.RegisterDeliveryAsync(Delivery(booking: "B-2", registration: "abc 123")));
    }

    [Fact]
    public async Task A_car_can_be_rented_again_once_returned()
    {
        await _service.RegisterDeliveryAsync(Delivery(booking: "B-1", registration: "ABC123"));
        await _service.RegisterReturnAsync(Return(booking: "B-1", days: 1, odometer: 12_100));

        var second = await _service.RegisterDeliveryAsync(
            Delivery(booking: "B-2", registration: "ABC123", odometer: 12_100, at: DeliveredAt.AddDays(2)));

        Assert.Equal("Active", second.Status);
    }

    [Fact]
    public async Task Unknown_category_is_rejected_at_delivery()
    {
        await Assert.ThrowsAsync<UnknownCarCategoryException>(
            () => _service.RegisterDeliveryAsync(Delivery(category: "Motorbike")));
        Assert.Null(await _repository.GetAsync("B-1001"));
    }

    [Fact]
    public async Task Category_without_a_formula_in_this_installation_is_rejected_at_delivery()
    {
        var service = new RentalService(_repository, _rates, new PriceCalculator([new SmallCarPricing()]));

        await Assert.ThrowsAsync<UnknownCarCategoryException>(
            () => service.RegisterDeliveryAsync(Delivery(category: "Truck")));
    }

    [Fact]
    public async Task Missing_delivery_time_and_odometer_are_rejected()
    {
        await Assert.ThrowsAsync<InvalidRentalDataException>(() => _service.RegisterDeliveryAsync(
            new RegisterDeliveryCommand("B-1", "ABC123", "C-1", "Combi", null, 100)));
        await Assert.ThrowsAsync<InvalidRentalDataException>(() => _service.RegisterDeliveryAsync(
            new RegisterDeliveryCommand("B-1", "ABC123", "C-1", "Combi", DeliveredAt, null)));
    }

    [Fact]
    public async Task Return_of_unknown_booking_is_rejected()
    {
        await Assert.ThrowsAsync<RentalNotFoundException>(() => _service.RegisterReturnAsync(Return(booking: "NOPE")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Return_requires_a_booking_number(string? booking)
    {
        await Assert.ThrowsAsync<InvalidRentalDataException>(
            () => _service.RegisterReturnAsync(new RegisterReturnCommand(booking, DeliveredAt, 100)));
    }

    [Fact]
    public async Task Missing_return_time_and_odometer_are_rejected()
    {
        await _service.RegisterDeliveryAsync(Delivery());

        await Assert.ThrowsAsync<InvalidRentalDataException>(
            () => _service.RegisterReturnAsync(new RegisterReturnCommand("B-1001", null, 12_100)));
        await Assert.ThrowsAsync<InvalidRentalDataException>(
            () => _service.RegisterReturnAsync(new RegisterReturnCommand("B-1001", DeliveredAt.AddDays(1), null)));
    }

    [Fact]
    public async Task Return_cannot_be_registered_twice()
    {
        await _service.RegisterDeliveryAsync(Delivery());
        await _service.RegisterReturnAsync(Return());

        await Assert.ThrowsAsync<RentalAlreadyReturnedException>(() => _service.RegisterReturnAsync(Return()));
    }

    [Fact]
    public async Task List_can_filter_by_status()
    {
        await _service.RegisterDeliveryAsync(Delivery(booking: "B-1", registration: "AAA111"));
        await _service.RegisterDeliveryAsync(Delivery(booking: "B-2", registration: "BBB222"));
        await _service.RegisterReturnAsync(Return(booking: "B-1"));

        Assert.Equal(2, (await _service.ListAsync(RentalStatusFilter.All)).Count);
        Assert.Equal("B-2", Assert.Single(await _service.ListAsync(RentalStatusFilter.Active)).BookingNumber);
        Assert.Equal("B-1", Assert.Single(await _service.ListAsync(RentalStatusFilter.Returned)).BookingNumber);
    }

    [Fact]
    public async Task Get_unknown_booking_throws_not_found()
    {
        await Assert.ThrowsAsync<RentalNotFoundException>(() => _service.GetAsync("NOPE"));
    }

    [Theory]
    [InlineData("SmallCar", 1500.00)]
    [InlineData("Combi", 2450.00)]
    [InlineData("Truck", 3000.00)]
    public async Task Quote_gives_the_same_price_as_the_return_without_registering_it(string category, decimal expectedPrice)
    {
        await _service.RegisterDeliveryAsync(Delivery(category: category));

        var quote = await _service.QuoteReturnAsync(Return(days: 3, odometer: 12_200));

        Assert.Equal(expectedPrice, quote.Price);
        Assert.Equal(3, quote.RentalDays);
        Assert.Equal(200, quote.DrivenKm);
        Assert.Equal("Active", (await _service.GetAsync("B-1001")).Status);
        Assert.Equal(expectedPrice, (await _service.RegisterReturnAsync(Return(days: 3, odometer: 12_200))).Price);
    }

    [Fact]
    public async Task Quote_applies_the_same_rules_as_the_return()
    {
        await _service.RegisterDeliveryAsync(Delivery());

        await Assert.ThrowsAsync<InvalidReturnException>(() => _service.QuoteReturnAsync(Return(odometer: 11_999)));
        await Assert.ThrowsAsync<InvalidReturnException>(() => _service.QuoteReturnAsync(Return(days: -1)));
        await Assert.ThrowsAsync<RentalNotFoundException>(() => _service.QuoteReturnAsync(Return(booking: "NOPE")));

        await _service.RegisterReturnAsync(Return());
        await Assert.ThrowsAsync<RentalAlreadyReturnedException>(() => _service.QuoteReturnAsync(Return()));
    }

    [Fact]
    public async Task Quote_uses_the_rates_locked_at_delivery()
    {
        await _service.RegisterDeliveryAsync(Delivery(category: "SmallCar"));
        _rates.Rates = new PriceParameters(900m, 9m);

        var quote = await _service.QuoteReturnAsync(Return(days: 2));

        Assert.Equal(1000m, quote.Price);
    }
}
