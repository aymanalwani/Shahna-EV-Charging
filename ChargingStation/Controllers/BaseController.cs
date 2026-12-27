using ChargingStation.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

public class BaseController : Controller
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var session = context.HttpContext.Session;
        var role = session.GetString("Role");
        var userId = session.GetInt32("UserId");

        if (userId == null && !IsPublicAction(context))
        {
            context.Result = new RedirectToActionResult("Login", "Account", null);
            return;
        }

        // Re-check the account on every request, not just at sign-in
        // (so a user who is disabled or whose subscription is paused is signed out immediately)
        // and that the password version matches: a password change on another device ends this session
        if (userId != null && !IsAccountStillActive(context, role, userId.Value, session.GetInt32("PwVer") ?? -1))
        {
            session.Clear();
            context.Result = new RedirectToActionResult("Login", "Account", null);
            return;
        }

        // Users still on a temporary password can't open any page until they change it
        // (Account pages are exempt: they hold the change page itself and sign-out)
        if (session.GetString("MustChangePassword") == "true"
            && context.RouteData.Values["controller"]?.ToString() != "Account")
        {
            context.Result = new RedirectToActionResult("ForceChangePassword", "Account", null);
            return;
        }

        ViewBag.CurrentUserName = session.GetString("UserName");
        ViewBag.IsLoggedIn = userId != null;
        ViewBag.UserRole = role;

        base.OnActionExecuting(context);
    }

    private static bool IsAccountStillActive(ActionExecutingContext context, string? role, int userId, int pwVer)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<ChargingStationContext>();
        return role switch
        {
            "owner" => db.Owners.Any(o => o.OwnerId == userId && o.PasswordVersion == pwVer),
            "customer" => db.Customers.Any(c => c.CustomerId == userId && c.PasswordVersion == pwVer),
            "stationAdmin" => db.StationAdmins.Any(a => a.AdminId == userId && a.PasswordVersion == pwVer
                && a.IsActive && a.SubscriptionStatus == "Active"),
            "staff" => db.Staff.Any(s => s.StaffId == userId && s.PasswordVersion == pwVer && s.IsActive
                && (s.Admin == null || (s.Admin.IsActive && s.Admin.SubscriptionStatus == "Active"))
                && (s.Station == null || s.Station.IsActive)),
            _ => false
        };
    }

    private bool IsPublicAction(ActionExecutingContext context)
    {
        var controller = context.RouteData.Values["controller"]?.ToString();
        var action = context.RouteData.Values["action"]?.ToString();

        return controller == "Account" && (action == "Login" || action == "CustomerLogin" || action == "ForgotPassword" || action == "VerifyOTP" || action == "ResetPassword");
    }
}
