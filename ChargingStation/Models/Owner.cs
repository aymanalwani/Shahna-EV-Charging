using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class Owner
{
    public int OwnerId { get; set; }

    public string Name { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string Password { get; set; } = null!;

    public bool MustChangePassword { get; set; }

    public int FailedLoginCount { get; set; }

    public DateTime? LockoutEnd { get; set; }

    public DateTime? LastFailedLogin { get; set; }

    public int PasswordVersion { get; set; }

    public virtual ICollection<StationAdmin> StationAdmins { get; set; } = new List<StationAdmin>();
}
