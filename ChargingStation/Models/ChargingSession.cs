using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class ChargingSession
{
    public int SessionId { get; set; }

    public DateTime? StartTime { get; set; }

    public DateTime? EndTime { get; set; }

    public decimal? KWhConsumed { get; set; }

    public decimal? TotalPrice { get; set; }

    public int? PointsEarned { get; set; }

    public string? SessionStatus { get; set; }

    public int? StaffId { get; set; }

    public int? CustomerId { get; set; }

    public int? StationId { get; set; }

    public string? MeterPhotoPath { get; set; }

    public virtual Customer? Customer { get; set; }

    public virtual Review? Review { get; set; }

    public virtual Staff? Staff { get; set; }

    public virtual Station? Station { get; set; }
}
