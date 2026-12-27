using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class CustomerCoupon
{
    public int CouponId { get; set; }

    public string Status { get; set; } = null!;

    public DateTime? RedeemedDate { get; set; }

    public int? CustomerId { get; set; }

    public int? RewardId { get; set; }

    public virtual Customer? Customer { get; set; }

    public virtual RewardPartner? Reward { get; set; }
}
