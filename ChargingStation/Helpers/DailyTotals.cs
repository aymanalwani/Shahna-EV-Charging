using ChargingStation.Models;

namespace ChargingStation.Helpers
{
    // Revenue and session count per day, for the dashboard chart
    public record DailyTotal(DateTime Day, decimal Revenue, int Sessions);

    public static class DailyTotals
    {
        // The last `days` days up to today, from completed sessions only, grouped in SQL
        public static List<DailyTotal> Last(IQueryable<ChargingSession> sessions, DateTime today, int days = 30)
        {
            var from = today.Date.AddDays(1 - days);
            var to = today.Date.AddDays(1);
            var rows = sessions
                .Where(s => s.SessionStatus == "Completed" && s.StartTime >= from && s.StartTime < to)
                .GroupBy(s => s.StartTime!.Value.Date)
                .Select(g => new { Day = g.Key, Revenue = g.Sum(s => s.TotalPrice) ?? 0, Count = g.Count() })
                .ToList();
            return Fill(rows.Select(r => new DailyTotal(r.Day, r.Revenue, r.Count)), from, days);
        }

        // One entry per day in order; days with no sessions are zero
        public static List<DailyTotal> Fill(IEnumerable<DailyTotal> rows, DateTime from, int days)
        {
            var byDay = rows.ToDictionary(r => r.Day.Date);
            return Enumerable.Range(0, days)
                .Select(i => from.Date.AddDays(i))
                .Select(d => byDay.TryGetValue(d, out var r) ? r : new DailyTotal(d, 0, 0))
                .ToList();
        }
    }
}
