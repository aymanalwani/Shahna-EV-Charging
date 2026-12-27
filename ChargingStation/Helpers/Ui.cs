namespace ChargingStation.Helpers
{
    // Statuses shown on several pages: CSS class (dot color) and text in both languages
    public static class Ui
    {
        public static (string Css, string Ar, string En) Ticket(string? status) => status switch
        {
            "Open" => ("status-warn", "مفتوحة", "Open"),
            "InProgress" => ("status-on", "قيد المعالجة", "In progress"),
            "Closed" => ("status-idle", "مغلقة", "Closed"),
            _ => ("status-idle", status ?? "—", status ?? "—")
        };

        // DayOfWeek is stored in English (Sunday...). null = every day
        public static (string Ar, string En) Day(string? day) => day switch
        {
            null or "" => ("كل الأيام", "Every day"),
            "Sunday" => ("الأحد", "Sunday"), "Monday" => ("الاثنين", "Monday"), "Tuesday" => ("الثلاثاء", "Tuesday"),
            "Wednesday" => ("الأربعاء", "Wednesday"), "Thursday" => ("الخميس", "Thursday"), "Friday" => ("الجمعة", "Friday"),
            "Saturday" => ("السبت", "Saturday"),
            _ => (day, day)
        };

        public static readonly string[] Days = { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };

    }
}
