using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class PricingSchedule
{
    public int PriceId { get; set; }

    public int StationId { get; set; }

    public DateOnly EffectiveDate { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public decimal PricePerKwh { get; set; }

    public string? Label { get; set; }

    public virtual Station Station { get; set; } = null!;
}
