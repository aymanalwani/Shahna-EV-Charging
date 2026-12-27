using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class Staff
{
    public int StaffId { get; set; }

    public string Name { get; set; } = null!;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string Password { get; set; } = null!;

    public int? AdminId { get; set; }

    public int? StationId { get; set; }

    public bool IsActive { get; set; }

    public bool MustChangePassword { get; set; }

    public int FailedLoginCount { get; set; }

    public DateTime? LockoutEnd { get; set; }

    public DateTime? LastFailedLogin { get; set; }

    public int PasswordVersion { get; set; }

    public virtual StationAdmin? Admin { get; set; }

    public virtual ICollection<ChargingSession> ChargingSessions { get; set; } = new List<ChargingSession>();

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    public virtual Station? Station { get; set; }
}
