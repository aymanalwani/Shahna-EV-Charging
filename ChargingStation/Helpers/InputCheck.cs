using System.Text.RegularExpressions;

namespace ChargingStation.Helpers
{
    // Server-side form validation: HTML limits (required, max, min) only run in the browser and can be bypassed.
    // Limits match the database column sizes, so users get a clear message instead of a 500.
    // Each method returns the error message, or null if the input is valid.
    public static class InputCheck
    {
        public static string? Text(string? value, string field, int max, bool required = true)
        {
            if (string.IsNullOrWhiteSpace(value)) return required ? $"{field} مطلوب" : null;
            return value.Length > max ? $"{field} لازم يكون {max} حرف أو أقل" : null;
        }

        // The phone column is 10 characters
        public static string? Phone(string? phone) =>
            string.IsNullOrWhiteSpace(phone) || Regex.IsMatch(phone, @"^\d{7,10}$")
                ? null
                : "رقم الهاتف لازم يكون أرقام بس، من 7 لـ 10 خانات";

        public static string? Range(decimal value, string field, decimal min, decimal max) =>
            value < min || value > max ? $"{field} لازم يكون بين {min} و {max}" : null;

        // Same format Start Session searches with, so every saved plate can be found
        public static readonly Regex PlatePattern = new(@"^\d{1,2}-\d{1,5}$");
        public const string PlateMessage = "صيغة اللوحة غير صحيحة. المثال الصحيح: 12-34567";
    }
}
