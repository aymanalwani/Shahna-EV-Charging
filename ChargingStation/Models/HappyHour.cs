using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class HappyHour
{
    public int HappyHourId { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public decimal? PointsMultiplier { get; set; }

    public string? DayOfWeek { get; set; }

    public bool? IsActive { get; set; }

    public int? StationId { get; set; }

    public virtual Station? Station { get; set; }
}
