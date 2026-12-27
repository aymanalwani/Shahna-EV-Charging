using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class TierConfig
{
    public int TierId { get; set; }

    public string TierName { get; set; } = null!;

    public int MinPoints { get; set; }

    public int BonusPoints { get; set; }
}
