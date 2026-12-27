using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class Review
{
    public int ReviewId { get; set; }

    public int Rating { get; set; }

    public string? Comment { get; set; }

    public DateTime? CreatedAt { get; set; }

    public int? CustomerId { get; set; }

    public int? StaffId { get; set; }

    public int? StationId { get; set; }

    public int? SessionId { get; set; }

    public virtual Customer? Customer { get; set; }

    public virtual ChargingSession? Session { get; set; }

    public virtual Staff? Staff { get; set; }

    public virtual Station? Station { get; set; }
}
