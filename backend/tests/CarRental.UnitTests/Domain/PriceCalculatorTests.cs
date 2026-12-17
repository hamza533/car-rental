using CarRental.Domain;

namespace CarRental.UnitTests.Domain;

public class PriceCalculatorTests
{
    private static readonly PriceParameters Rates = new(baseDailyRate: 500m, baseKmPrice: 2.5m);
    private readonly PriceCalculator _calculator = PriceCalculator.Default;

    [Fact]
    public void Small_car_is_daily_rate_times_days()
    {
        Assert.Equal(1500.00m, _calculator.Calculate(CarCategory.SmallCar, days: 3, km: 200, Rates));
    }

    [Fact]
    public void Small_car_price_does_not_depend_on_distance()
    {
        var shortTrip = _calculator.Calculate(CarCategory.SmallCar, days: 2, km: 0, Rates);
        var longTrip = _calculator.Calculate(CarCategory.SmallCar, days: 2, km: 5000, Rates);

        Assert.Equal(1000.00m, shortTrip);
        Assert.Equal(shortTrip, longTrip);
    }

    [Fact]
    public void Combi_is_daily_rate_times_days_times_1_3_plus_km_price_times_km()
    {
        // 500 * 3 * 1.3 + 2.5 * 200 = 1950 + 500
        Assert.Equal(2450.00m, _calculator.Calculate(CarCategory.Combi, days: 3, km: 200, Rates));
    }

    [Fact]
    public void Truck_is_daily_rate_times_days_times_1_5_plus_km_price_times_km_times_1_5()
    {
        // 500 * 3 * 1.5 + 2.5 * 200 * 1.5 = 2250 + 750
        Assert.Equal(3000.00m, _calculator.Calculate(CarCategory.Truck, days: 3, km: 200, Rates));
    }

    [Theory]
    [InlineData(CarCategory.SmallCar, 500.00)]
    [InlineData(CarCategory.Combi, 650.00)]
    [InlineData(CarCategory.Truck, 750.00)]
    public void One_day_without_driving(CarCategory category, decimal expected)
    {
        Assert.Equal(expected, _calculator.Calculate(category, days: 1, km: 0, Rates));
    }

    [Fact]
    public void Both_parameters_change_the_price()
    {
        var otherRates = new PriceParameters(baseDailyRate: 800m, baseKmPrice: 4m);

        // 800 * 2 * 1.5 + 4 * 100 * 1.5 = 2400 + 600
        Assert.Equal(3000.00m, _calculator.Calculate(CarCategory.Truck, days: 2, km: 100, otherRates));
    }

    [Fact]
    public void Result_is_rounded_to_cents_with_midpoint_away_from_zero()
    {
        var rates = new PriceParameters(baseDailyRate: 0.05m, baseKmPrice: 0m);

        // 0.05 * 1.3 = 0.065 -> 0.07 (banker's rounding would give 0.06)
        Assert.Equal(0.07m, _calculator.Calculate(CarCategory.Combi, days: 1, km: 0, rates));
    }

    [Fact]
    public void Every_category_has_a_pricing_formula()
    {
        // Fails if a category is added to the enum without a formula.
        foreach (var category in Enum.GetValues<CarCategory>())
        {
            Assert.True(_calculator.Supports(category), $"No formula for {category}");
        }

        Assert.Equal(Enum.GetValues<CarCategory>().Length, _calculator.Formulas.Count);
        Assert.All(_calculator.Formulas, f => Assert.False(string.IsNullOrWhiteSpace(f.FormulaDescription)));
    }

    [Fact]
    public void Missing_formula_throws_unknown_category()
    {
        var onlySmallCars = new PriceCalculator([new SmallCarPricing()]);

        Assert.Throws<UnknownCarCategoryException>(
            () => onlySmallCars.Calculate(CarCategory.Truck, days: 1, km: 0, Rates));
    }

    [Fact]
    public void A_new_formula_can_be_plugged_in_without_changing_the_calculator()
    {
        var calculator = new PriceCalculator([new FlatFeePricing()]);

        Assert.Equal(99.00m, calculator.Calculate(CarCategory.SmallCar, days: 7, km: 700, Rates));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Days_must_be_at_least_one(int days)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _calculator.Calculate(CarCategory.SmallCar, days, km: 0, Rates));
    }

    [Fact]
    public void Km_cannot_be_negative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _calculator.Calculate(CarCategory.Combi, days: 1, km: -1, Rates));
    }

    [Theory]
    [InlineData(-0.01, 1)]
    [InlineData(1, -0.01)]
    public void Negative_rates_are_rejected(decimal dailyRate, decimal kmPrice)
    {
        Assert.Throws<InvalidPriceParametersException>(() => new PriceParameters(dailyRate, kmPrice));
    }

    [Fact]
    public void Zero_rates_are_allowed()
    {
        var free = new PriceParameters(0m, 0m);

        Assert.Equal(0m, _calculator.Calculate(CarCategory.Truck, days: 5, km: 500, free));
    }

    private sealed class FlatFeePricing : IPricingFormula
    {
        public CarCategory Category => CarCategory.SmallCar;

        public decimal Calculate(int days, int km, PriceParameters parameters) => 99m;
    }
}
