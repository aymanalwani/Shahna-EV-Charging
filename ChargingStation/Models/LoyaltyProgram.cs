using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class LoyaltyProgram
{
    public int LoyaltyId { get; set; }

    public int? TotalPoints { get; set; }

    public int? LifetimePoints { get; set; }

    public string? CurrentTier { get; set; }

    public DateTime? LastUpdated { get; set; }

    public int? CustomerId { get; set; }

    public virtual Customer? Customer { get; set; }
}
