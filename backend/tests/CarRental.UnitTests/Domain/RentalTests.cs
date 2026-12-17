using CarRental.Domain;

namespace CarRental.UnitTests.Domain;

public class RentalTests
{
    private static readonly DateTimeOffset DeliveredAt = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly PriceParameters Rates = new(500m, 2.5m);

    private static Rental Deliver(
        CarCategory category = CarCategory.Combi,
        string? booking = "B-1001",
        string? registration = "ABC123",
        string? customer = "19850312-1234",
        int odometer = 12_000) =>
        Rental.RegisterDelivery(booking, registration, customer, category, DeliveredAt, odometer, Rates);

    [Fact]
    public void Delivery_records_all_information_and_is_active()
    {
        var rental = Deliver();

        Assert.Equal("B-1001", rental.BookingNumber);
        Assert.Equal("ABC123", rental.RegistrationNumber);
        Assert.Equal("19850312-1234", rental.CustomerId);
        Assert.Equal(CarCategory.Combi, rental.CarCategory);
        Assert.Equal(DeliveredAt, rental.DeliveredAt);
        Assert.Equal(12_000, rental.DeliveryOdometerKm);
        Assert.Equal(Rates, rental.PriceParameters);
        Assert.True(rental.IsActive);
        Assert.Null(rental.Price);
        Assert.Null(rental.RentalDays);
        Assert.Null(rental.DrivenKm);
    }

    [Fact]
    public void Registration_number_is_normalized()
    {
        Assert.Equal("ABC123", Deliver(registration: " abc 123 ").RegistrationNumber);
    }

    [Fact]
    public void Times_are_stored_in_utc()
    {
        var local = new DateTimeOffset(2026, 3, 1, 11, 0, 0, TimeSpan.FromHours(2));
        var rental = Rental.RegisterDelivery("B-1", "ABC123", "C-1", CarCategory.SmallCar, local, 0, Rates);

        Assert.Equal(TimeSpan.Zero, rental.DeliveredAt.Offset);
        Assert.Equal(DeliveredAt, rental.DeliveredAt);
    }

    [Theory]
    [InlineData(null, "ABC123", "C-1")]
    [InlineData(" ", "ABC123", "C-1")]
    [InlineData("B-1", null, "C-1")]
    [InlineData("B-1", "  ", "C-1")]
    [InlineData("B-1", "ABC123", null)]
    [InlineData("B-1", "ABC123", "")]
    public void Delivery_requires_booking_registration_and_customer(
        string? booking, string? registration, string? customer)
    {
        Assert.Throws<InvalidRentalDataException>(() => Deliver(booking: booking, registration: registration, customer: customer));
    }

    [Fact]
    public void Delivery_rejects_too_long_values()
    {
        Assert.Throws<InvalidRentalDataException>(() => Deliver(booking: new string('B', Rental.MaxBookingNumberLength + 1)));
    }

    [Fact]
    public void Delivery_rejects_negative_odometer()
    {
        Assert.Throws<InvalidRentalDataException>(() => Deliver(odometer: -1));
    }

    [Fact]
    public void Delivery_rejects_missing_time()
    {
        Assert.Throws<InvalidRentalDataException>(
            () => Rental.RegisterDelivery("B-1", "ABC123", "C-1", CarCategory.SmallCar, default, 0, Rates));
    }

    [Fact]
    public void Delivery_rejects_undefined_category()
    {
        Assert.Throws<UnknownCarCategoryException>(() => Deliver(category: (CarCategory)99));
    }

    [Fact]
    public void Return_calculates_price_and_closes_the_rental()
    {
        var rental = Deliver(CarCategory.Combi, odometer: 12_000);

        var price = rental.RegisterReturn(DeliveredAt.AddDays(3), 12_200, PriceCalculator.Default);

        Assert.Equal(2450.00m, price);
        Assert.Equal(price, rental.Price);
        Assert.False(rental.IsActive);
        Assert.Equal(3, rental.RentalDays);
        Assert.Equal(200, rental.DrivenKm);
        Assert.Equal(12_200, rental.ReturnOdometerKm);
        Assert.Equal(DeliveredAt.AddDays(3), rental.ReturnedAt);
    }

    [Fact]
    public void Same_odometer_reading_on_return_means_zero_km()
    {
        var rental = Deliver(CarCategory.Truck);

        var price = rental.RegisterReturn(DeliveredAt.AddHours(2), 12_000, PriceCalculator.Default);

        Assert.Equal(0, rental.DrivenKm);
        Assert.Equal(750.00m, price);
    }

    [Fact]
    public void Return_cannot_be_registered_twice()
    {
        var rental = Deliver();
        rental.RegisterReturn(DeliveredAt.AddDays(1), 12_100, PriceCalculator.Default);

        Assert.Throws<RentalAlreadyReturnedException>(
            () => rental.RegisterReturn(DeliveredAt.AddDays(2), 12_200, PriceCalculator.Default));
    }

    [Fact]
    public void Return_before_delivery_is_rejected_and_rental_stays_active()
    {
        var rental = Deliver();

        Assert.Throws<InvalidReturnException>(
            () => rental.RegisterReturn(DeliveredAt.AddMinutes(-1), 12_100, PriceCalculator.Default));
        Assert.True(rental.IsActive);
    }

    [Fact]
    public void Odometer_lower_than_at_delivery_is_rejected()
    {
        var rental = Deliver(odometer: 12_000);

        Assert.Throws<InvalidReturnException>(
            () => rental.RegisterReturn(DeliveredAt.AddDays(1), 11_999, PriceCalculator.Default));
        Assert.True(rental.IsActive);
    }

    [Fact]
    public void Return_uses_the_rates_captured_at_delivery()
    {
        var rental = Rental.RegisterDelivery(
            "B-1", "ABC123", "C-1", CarCategory.SmallCar, DeliveredAt, 0, new PriceParameters(100m, 1m));

        var price = rental.RegisterReturn(DeliveredAt.AddDays(2), 0, PriceCalculator.Default);

        Assert.Equal(200.00m, price);
    }
}
