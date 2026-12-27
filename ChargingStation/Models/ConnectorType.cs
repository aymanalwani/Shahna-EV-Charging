using System;
using System.Collections.Generic;

namespace ChargingStation.Models;

public partial class ConnectorType
{
    public int ConnectorTypeId { get; set; }

    public string Name { get; set; } = null!;

    public string Code { get; set; } = null!;

    public virtual ICollection<StationConnectorType> StationConnectorTypes { get; set; } = new List<StationConnectorType>();
}
