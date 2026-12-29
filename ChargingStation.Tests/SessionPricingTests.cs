using ChargingStation.Models;
using ChargingStation.Services;

namespace ChargingStation.Tests;

public class SessionPricingTests
{
    // Monday 30 Dec 2024, so DayOfWeek-based happy hours are predictable
    private static readonly DateTime Day = new(2024, 12, 30);
    private static readonly HappyHour[] NoHappyHours = [];
    private static readonly PricingSchedule[] NoSlots = [];

    private static PricingSchedule Slot(string from, string to, decimal price, DateOnly? effective = null) => new()
    {
        StartTime = TimeOnly.Parse(from),
        EndTime = TimeOnly.Parse(to),
        PricePerKwh = price,
        EffectiveDate = effective ?? new DateOnly(2024, 1, 1)
    };

    [Fact]
    public void No_schedule_uses_the_station_default_price()
    {
        var r = SessionPricing.Calculate(Day.AddHours(10), Day.AddHours(11), 10m, NoSlots, NoHappyHours, 0.5m);

        Assert.Equal(5.000m, r.TotalPrice);
        Assert.Equal(5m, r.WeightedPrice);
    }

    [Fact]
    public void Price_keeps_three_decimals_for_fils()
    {
        var r = SessionPricing.Calculate(Day.AddHours(10), Day.AddHours(11), 3m, NoSlots, NoHappyHours, 0.235m);

        Assert.Equal(0.705m, r.TotalPrice);
    }

    [Fact]
    public void Session_crossing_two_periods_is_priced_per_period()
    {
        // 10:00 to 12:00, the price changes at 11:00: half the energy at each price
        var slots = new[] { Slot("00:00", "11:00", 0.2m), Slot("11:00", "23:59", 0.4m) };

        var r = SessionPricing.Calculate(Day.AddHours(10), Day.AddHours(12), 10m, slots, NoHappyHours, 1m);

        Assert.Equal(3.000m, r.TotalPrice); // 5 x 0.2 + 5 x 0.4
    }

    [Fact]
    public void Overnight_period_crosses_midnight()
    {
        var slots = new[] { Slot("22:00", "06:00", 0.1m) };

        var r = SessionPricing.Calculate(Day.AddHours(23), Day.AddHours(25), 4m, slots, NoHappyHours, 1m);

        Assert.Equal(0.400m, r.TotalPrice);
    }

    [Fact]
    public void Newest_effective_schedule_wins()
    {
        var slots = new[]
        {
            Slot("00:00", "23:59", 0.2m, new DateOnly(2024, 1, 1)),
            Slot("00:00", "23:59", 0.3m, new DateOnly(2024, 6, 1))
        };

        var r = SessionPricing.Calculate(Day.AddHours(10), Day.AddHours(11), 10m, slots, NoHappyHours, 1m);

        Assert.Equal(3.000m, r.TotalPrice);
    }

    [Fact]
    public void Happy_hour_multiplies_points_but_not_price()
    {
        var happy = new[] { new HappyHour { StartTime = new(10, 0), EndTime = new(12, 0), PointsMultiplier = 2m } };

        var r = SessionPricing.Calculate(Day.AddHours(10), Day.AddHours(11), 10m, NoSlots, happy, 0.5m);

        Assert.Equal(5.000m, r.TotalPrice);
        Assert.Equal(10m, r.WeightedPrice);
    }

    [Fact]
    public void Happy_hour_on_another_day_does_not_apply()
    {
        var happy = new[] { new HappyHour { StartTime = new(10, 0), EndTime = new(12, 0), PointsMultiplier = 2m, DayOfWeek = "Friday" } };

        var r = SessionPricing.Calculate(Day.AddHours(10), Day.AddHours(11), 10m, NoSlots, happy, 0.5m);

        Assert.Equal(5m, r.WeightedPrice);
    }

    [Theory]
    [InlineData(5.0, 10, 3, 53)]  // 5 JOD x 10 points + tier bonus 3
    [InlineData(1.99, 1, 0, 1)]   // partial points are dropped, not rounded up
    [InlineData(0.0, 10, 5, 5)]   // a free session still gets the tier bonus
    public void Points_are_price_times_rate_plus_tier_bonus(double weightedPrice, int pointsPerDinar, int bonus, int expected)
    {
        Assert.Equal(expected, SessionPricing.Points((decimal)weightedPrice, pointsPerDinar, bonus));
    }
}
