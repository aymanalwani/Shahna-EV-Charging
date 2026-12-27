using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class RewardPartner
{
    public int RewardId { get; set; }

    public string PartnerName { get; set; } = null!;

    public string? RewardDescription { get; set; }

    public int PointsRequired { get; set; }

    public string? PartnerCode { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? ExpiredDate { get; set; }

    public virtual ICollection<CustomerCoupon> CustomerCoupons { get; set; } = new List<CustomerCoupon>();
}
