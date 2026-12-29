using ChargingStation.Helpers;
using ChargingStation.Models;

namespace ChargingStation.Services
{
    // Price and points of a finished charging session.
    // Pure logic with no database access, so it can be unit tested.
    public static class SessionPricing
    {
        public record Result(decimal TotalPrice, decimal WeightedPrice);

        // Energy is split by time; each part is priced at the period active then.
        // WeightedPrice = sum of (part price x happy-hour multiplier at that time), used for points.
        public static Result Calculate(DateTime startTime, DateTime endTime, decimal kWhConsumed,
            IReadOnlyList<PricingSchedule> slots, IReadOnlyList<HappyHour> happyHours, decimal defaultPricePerKwh)
        {
            // Cut points: start, end, and every pricing-period and happy-hour boundary inside the session (day by day)
            var boundaries = slots.SelectMany(s => new[] { s.StartTime, s.EndTime })
                .Concat(happyHours.SelectMany(h => new[] { h.StartTime, h.EndTime }))
                .Distinct()
                .ToList();
            var cuts = new List<DateTime> { startTime, endTime };
            for (var d = startTime.Date; d <= endTime.Date; d = d.AddDays(1))
                foreach (var t in boundaries)
                {
                    var c = d + t.ToTimeSpan();
                    if (c > startTime && c < endTime) cuts.Add(c);
                }
            cuts.Sort();

            double totalSeconds = (endTime - startTime).TotalSeconds;
            decimal totalPrice = 0;
            decimal weightedPrice = 0;
            for (int i = 0; i < cuts.Count - 1; i++)
            {
                var mid = cuts[i] + (cuts[i + 1] - cuts[i]) / 2;
                var midDate = DateOnly.FromDateTime(mid);
                var midTime = TimeOnly.FromDateTime(mid);
                var slot = slots
                    .Where(p => p.EffectiveDate <= midDate && TimeRange.Contains(p.StartTime, p.EndTime, midTime))
                    .OrderByDescending(p => p.EffectiveDate)
                    .FirstOrDefault();
                decimal price = slot?.PricePerKwh ?? defaultPricePerKwh;
                decimal share = totalSeconds > 0
                    ? (decimal)((cuts[i + 1] - cuts[i]).TotalSeconds / totalSeconds)
                    : 1m;
                decimal segmentPrice = kWhConsumed * share * price;
                totalPrice += segmentPrice;

                string midDow = mid.DayOfWeek.ToString();
                var happyHour = happyHours.FirstOrDefault(h => TimeRange.Contains(h.StartTime, h.EndTime, midTime)
                                                            && (h.DayOfWeek == null || h.DayOfWeek == midDow));
                weightedPrice += segmentPrice * (happyHour?.PointsMultiplier ?? 1m);
            }

            // 3 decimals: the Jordanian dinar has 1000 fils
            return new Result(Math.Round(totalPrice, 3), weightedPrice);
        }

        // Each dinar earns pointsPerDinar points (with happy-hour multipliers), plus the tier bonus
        public static int Points(decimal weightedPrice, int pointsPerDinar, int tierBonus) =>
            (int)(weightedPrice * pointsPerDinar) + tierBonus;
    }
}
