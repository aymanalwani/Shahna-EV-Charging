using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class StationAdmin
{
    public int AdminId { get; set; }

    public string Name { get; set; } = null!;

    public string? Phone { get; set; }

    public string Email { get; set; } = null!;

    public string Password { get; set; } = null!;

    public string SubscriptionStatus { get; set; } = null!;

    public int? OwnerId { get; set; }

    public bool IsActive { get; set; }

    public bool MustChangePassword { get; set; }

    public int FailedLoginCount { get; set; }

    public DateTime? LockoutEnd { get; set; }

    public DateTime? LastFailedLogin { get; set; }

    public int PasswordVersion { get; set; }

    public virtual Owner? Owner { get; set; }

    public virtual ICollection<Staff> Staff { get; set; } = new List<Staff>();

    public virtual ICollection<Station> Stations { get; set; } = new List<Station>();

    public virtual ICollection<SupportTicket> SupportTickets { get; set; } = new List<SupportTicket>();
}
