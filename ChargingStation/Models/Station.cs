using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class Station
{
    public int StationId { get; set; }

    public string StationName { get; set; } = null!;

    public string? LocationCoordinates { get; set; }

    public decimal KWhPrice { get; set; }

    public int? AdminId { get; set; }

    public bool IsActive { get; set; }

    public virtual StationAdmin? Admin { get; set; }

    public virtual ICollection<ChargingSession> ChargingSessions { get; set; } = new List<ChargingSession>();

    public virtual ICollection<HappyHour> HappyHours { get; set; } = new List<HappyHour>();

    public virtual ICollection<PricingSchedule> PricingSchedules { get; set; } = new List<PricingSchedule>();

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    public virtual ICollection<Staff> Staff { get; set; } = new List<Staff>();

    public virtual ICollection<StationConnectorType> StationConnectorTypes { get; set; } = new List<StationConnectorType>();
}
