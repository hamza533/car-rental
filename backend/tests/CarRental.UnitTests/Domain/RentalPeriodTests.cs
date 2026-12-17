using CarRental.Domain;

namespace CarRental.UnitTests.Domain;

public class RentalPeriodTests
{
    private static readonly DateTimeOffset Start = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, 1)] // returned immediately still costs one day
    [InlineData(1, 1)]
    [InlineData(23 * 60 + 59, 1)]
    [InlineData(24 * 60, 1)]
    [InlineData(24 * 60 + 1, 2)]
    [InlineData(49 * 60, 3)]
    [InlineData(72 * 60, 3)]
    [InlineData(30 * 24 * 60, 30)]
    public void Every_started_24_hour_period_is_charged(int minutes, int expectedDays)
    {
        Assert.Equal(expectedDays, RentalPeriod.CountDays(Start, Start.AddMinutes(minutes)));
    }

    [Fact]
    public void One_second_into_a_new_day_counts_as_a_new_day()
    {
        Assert.Equal(2, RentalPeriod.CountDays(Start, Start.AddDays(1).AddSeconds(1)));
    }

    [Fact]
    public void Return_before_delivery_is_rejected()
    {
        Assert.Throws<InvalidReturnException>(() => RentalPeriod.CountDays(Start, Start.AddMinutes(-1)));
    }

    [Fact]
    public void Time_zones_do_not_change_the_elapsed_time()
    {
        // 09:00 UTC to 11:00 the next day at UTC+2 is exactly 24 hours.
        var end = new DateTimeOffset(2026, 3, 2, 11, 0, 0, TimeSpan.FromHours(2));

        Assert.Equal(1, RentalPeriod.CountDays(Start, end));
    }
}
