using ChargingStation.Models;

namespace ChargingStation.Helpers
{
    // Emails must be unique across all account types (Owner / StationAdmin / Staff / Customer)
    // so sign-in and forgot-password resolve to exactly one account.
    public static class AccountUniqueness
    {
        // role + selfId: the account being edited, so its own email doesn't count as a duplicate
        public static bool EmailTaken(ChargingStationContext db, string? email, string role = "", int selfId = 0)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            return db.Owners.Any(o => o.Email == email && !(role == "owner" && o.OwnerId == selfId))
                || db.StationAdmins.Any(a => a.Email == email && !(role == "stationAdmin" && a.AdminId == selfId))
                || db.Staff.Any(s => s.Email == email && !(role == "staff" && s.StaffId == selfId))
                || db.Customers.Any(c => c.Email == email && !(role == "customer" && c.CustomerId == selfId));
        }

        // The email is the username: required, valid format, and within the 100-char column.
        // Returns the error message, or null if valid
        public static string? ValidateEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return "البريد الإلكتروني مطلوب، صاحب الحساب بيسجّل دخول فيه";
            if (email.Length > 100 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
                return "صيغة البريد الإلكتروني غير صحيحة";
            return null;
        }

        // Both checks (format + uniqueness): returns the first error, or null
        public static string? EmailError(ChargingStationContext db, string? email, string role = "", int selfId = 0) =>
            ValidateEmail(email) ?? (EmailTaken(db, email, role, selfId) ? EmailTakenMessage : null);

        public const string EmailTakenMessage = "هذا البريد الإلكتروني مسجل مسبقاً";
        public const string PhoneTakenMessage = "رقم الهاتف مسجل مسبقاً";
    }
}
