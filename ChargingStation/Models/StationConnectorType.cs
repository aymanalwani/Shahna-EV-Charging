using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class StationConnectorType
{
    public int StationConnectorId { get; set; }

    public int StationId { get; set; }

    public int ConnectorTypeId { get; set; }

    public virtual ConnectorType ConnectorType { get; set; } = null!;

    public virtual Station Station { get; set; } = null!;
}
