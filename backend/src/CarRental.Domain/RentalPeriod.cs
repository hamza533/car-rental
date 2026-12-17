namespace CarRental.Domain;

public static class RentalPeriod
{
    /// <summary>
    /// Number of days to charge: every started 24-hour period counts, with a minimum of one day.
    /// 3 hours gives 1, exactly 24 hours gives 1, 24 hours and 1 minute gives 2.
    /// Uses real elapsed time, so time zones and daylight-saving changes do not matter.
    /// </summary>
    public static int CountDays(DateTimeOffset start, DateTimeOffset end)
    {
        if (end < start)
        {
            throw new InvalidReturnException("Return time cannot be before delivery time.");
        }

        var ticks = (end - start).Ticks;
        var days = (ticks / TimeSpan.TicksPerDay) + (ticks % TimeSpan.TicksPerDay == 0 ? 0 : 1);
        return (int)Math.Max(1, days);
    }
}
