namespace ChargingStation.Helpers
{
    // Time-of-day ranges (pricing and happy hour).
    // If start is after end, the range crosses midnight (e.g. 22:00 -> 06:00).
    public static class TimeRange
    {
        public static bool Contains(TimeOnly start, TimeOnly end, TimeOnly t) =>
            start <= end ? (t >= start && t <= end) : (t >= start || t <= end);

        // The range as minutes from midnight; overnight ranges split in two
        private static IEnumerable<(int s, int e)> Parts(TimeOnly start, TimeOnly end)
        {
            int a = (int)start.ToTimeSpan().TotalMinutes, b = (int)end.ToTimeSpan().TotalMinutes;
            if (a < b) { yield return (a, b); yield break; }
            yield return (a, 1440);
            if (b > 0) yield return (0, b);
        }

        // Touching ends (17:00 ending one and starting the next) is not an overlap
        public static bool Overlaps(TimeOnly s1, TimeOnly e1, TimeOnly s2, TimeOnly e2) =>
            Parts(s1, e1).Any(p => Parts(s2, e2).Any(q => p.s < q.e && q.s < p.e));
    }
}
