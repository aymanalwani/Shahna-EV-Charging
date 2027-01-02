using ChargingStation.Helpers;

namespace ChargingStation.Tests;

public class DailyTotalsTests
{
    [Fact]
    public void Fill_gives_one_entry_per_day_with_zeros_for_empty_days()
    {
        var from = new DateTime(2026, 12, 1);
        var rows = new[] { new DailyTotal(new DateTime(2026, 12, 3), 4.5m, 2) };

        var days = DailyTotals.Fill(rows, from, 5);

        Assert.Equal(5, days.Count);
        Assert.Equal(from, days[0].Day);
        Assert.Equal(new DateTime(2026, 12, 5), days[4].Day);
        Assert.Equal(4.5m, days[2].Revenue);
        Assert.Equal(2, days[2].Sessions);
        Assert.Equal(0, days[0].Revenue + days[1].Revenue + days[3].Revenue + days[4].Revenue);
    }
}
