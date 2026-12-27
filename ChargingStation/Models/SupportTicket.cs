using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class SupportTicket
{
    public int TicketId { get; set; }

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public int? AdminId { get; set; }

    public int? CustomerId { get; set; }

    public virtual StationAdmin? Admin { get; set; }

    public virtual Customer? Customer { get; set; }
}
