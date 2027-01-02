using System.Globalization;

namespace ChargingStation.Helpers
{
    public static class Geo
    {
        // Station coordinates are stored as "lat,lng" text; (0, 0) when missing or invalid
        public static (double Lat, double Lng) Coords(string? text)
        {
            var parts = (text ?? "").Split(',');
            if (parts.Length == 2
                && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
                && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lng))
                return (lat, lng);
            return (0, 0);
        }
    }
}
