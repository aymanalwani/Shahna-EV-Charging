using ChargingStation.Helpers;
using ChargingStation.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace ChargingStation.Controllers
{
    // Inherits BaseController so a disabled account can't use the password pages either
    public class AccountController : BaseController
    {
        private readonly ChargingStationContext _Context;
        private readonly EmailHelper _emailHelper;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<AccountController> _logger;

        public AccountController(ChargingStationContext context, EmailHelper emailHelper,
            IWebHostEnvironment env, ILogger<AccountController> logger)
        {
            _Context = context;
            _emailHelper = emailHelper;
            _env = env;
            _logger = logger;
        }

        private const string EmailSendFailed = "تعذّر إرسال الكود لإيميلك حالياً، حاول مرة ثانية لاحقاً";

        // Sends the OTP; returns false if sending failed (instead of a 500 error).
        // Development only: if email is unavailable, the code is written to the server log so you can test without email.
        private bool TrySendOtp(string email, string title, string body, string code)
        {
            try
            {
                _emailHelper.SendEmail(email, "كود التحقق", title, body, code);
                return true;
            }
            catch (Exception ex)
            {
                if (_env.IsDevelopment())
                {
                    _logger.LogWarning("الإيميل ما انبعت ({Reason}). [تطوير فقط] كود {Email}: {Code}", ex.Message, email, code);
                    return true;
                }
                _logger.LogError(ex, "فشل إرسال كود التحقق إلى {Email}", email);
                return false;
            }
        }

        // --- LOGIN ---
        public IActionResult Login() => View();

        [HttpPost, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public IActionResult Login(string email, string password)
        {
            // Without this, an empty email would match accounts whose email is NULL
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password) || password.Length > PasswordPolicy.MaxLength)
            {
                ViewBag.Error = "بيانات الدخول غير صحيحة";
                return View();
            }

            // Emails are unique across all tables, so the first match is the account
            var owner = _Context.Owners.FirstOrDefault(u => u.Email == email);
            if (owner != null)
                return LoginAs(owner, password, owner.OwnerId, owner.Name, "owner", owner.Email);

            var admin = _Context.StationAdmins.FirstOrDefault(u => u.Email == email && u.IsActive);
            if (admin != null)
                return LoginAs(admin, password, admin.AdminId, admin.Name, "stationAdmin", admin.Email,
                    blockedReason: admin.SubscriptionStatus != "Active" ? StationSuspended : null);

            // Staff can't sign in if their admin's subscription is paused or their station is disabled
            var staff = _Context.Staff.Include(s => s.Admin).Include(s => s.Station)
                .FirstOrDefault(u => u.Email == email && u.IsActive);
            if (staff != null)
                return LoginAs(staff, password, staff.StaffId, staff.Name, "staff", staff.Email!,
                    blockedReason: (staff.Admin != null && staff.Admin.SubscriptionStatus != "Active")
                                   || (staff.Station != null && !staff.Station.IsActive) ? StationSuspended : null);

            var customer = _Context.Customers.FirstOrDefault(u => u.Email == email);
            if (customer != null)
                return LoginAs(customer, password, customer.CustomerId, customer.Name, "customer", customer.Email!);

            ViewBag.Error = InvalidLogin;
            return View();
        }

        private const string InvalidLogin = "بيانات الدخول غير صحيحة";
        private const string StationSuspended = "اشتراك المحطة موقوف، تواصل مع إدارة النظام";
        private const int MaxFailedLogins = 5;
        private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(15);

        // Password check with account lockout: 5 failed attempts on the same account = 15-minute lock,
        // regardless of device count (the per-IP limit alone doesn't stop an attacker with many devices)
        private IActionResult LoginAs(ILoginAccount account, string password, int id, string name, string role, string email,
            string? blockedReason = null)
        {
            if (account.LockoutEnd > DateTime.Now)
            {
                ViewBag.Error = "الحساب مقفل مؤقتاً بسبب محاولات دخول خاطئة كثيرة. حاول بعد 15 دقيقة";
                return View("Login");
            }

            if (!BCrypt.Net.BCrypt.Verify(password, account.Password))
            {
                // Old failures expire: if the last one was over 15 minutes ago, the count restarts
                if (account.LastFailedLogin == null || DateTime.Now - account.LastFailedLogin > FailureWindow)
                    account.FailedLoginCount = 0;
                account.FailedLoginCount++;
                account.LastFailedLogin = DateTime.Now;
                if (account.FailedLoginCount >= MaxFailedLogins)
                {
                    account.LockoutEnd = DateTime.Now.Add(LockoutDuration);
                    account.FailedLoginCount = 0;
                }
                _Context.SaveChanges();
                ViewBag.Error = InvalidLogin;
                return View("Login");
            }

            account.FailedLoginCount = 0;
            account.LockoutEnd = null;
            account.LastFailedLogin = null;
            _Context.SaveChanges();

            if (blockedReason != null)
            {
                ViewBag.Error = blockedReason;
                return View("Login");
            }

            var result = SetSessionAndRedirect(id, name, role, email);
            // Password version at sign-in: if the password changes on another device, this session ends
            HttpContext.Session.SetInt32("PwVer", account.PasswordVersion);
            if (account.MustChangePassword)
            {
                HttpContext.Session.SetString("MustChangePassword", "true");
                return RedirectToAction("ForceChangePassword");
            }
            return result;
        }

        // --- OTP HELPERS ---
        private const int MaxOtpAttempts = 5;

        // Cryptographically secure (plain Random is predictable): 6 digits, 100000-999999
        private static string NewOtpCode() =>
            System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

        // Counts wrong attempts; at the limit the code is deleted and a new one must be requested. Returns true if deleted
        private bool RegisterFailedOtp(OtpRequest otpRecord)
        {
            var key = "OtpFails_" + otpRecord.Purpose;
            int fails = (HttpContext.Session.GetInt32(key) ?? 0) + 1;
            if (fails < MaxOtpAttempts)
            {
                HttpContext.Session.SetInt32(key, fails);
                return false;
            }
            HttpContext.Session.Remove(key);
            _Context.OtpRequests.Remove(otpRecord);
            _Context.SaveChanges();
            return true;
        }

        // --- FORGOT PASSWORD ---
        public IActionResult ForgotPassword() => View();

        [HttpPost, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public IActionResult ForgotPassword(string email)
        {
            // An empty email would match accounts whose email is NULL
            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Error = "يرجى إدخال البريد الإلكتروني";
                return View();
            }

            var userExists = _Context.Owners.Any(u => u.Email == email) ||
                              _Context.StationAdmins.Any(u => u.Email == email) ||
                              _Context.Staff.Any(u => u.Email == email) ||
                              _Context.Customers.Any(u => u.Email == email);

            if (!userExists)
            {
                ViewBag.Error = "الإيميل غير موجود";
                return View();
            }

            // Remove older OTPs for the same email and purpose
            var oldOtps = _Context.OtpRequests
                .Where(o => o.Email == email && o.Purpose == "forgotPassword")
                .ToList();
            _Context.OtpRequests.RemoveRange(oldOtps);

            string otpCode = NewOtpCode();
            // New code = new attempt counter, and any earlier verification is revoked (so the email can't be swapped after verifying)
            HttpContext.Session.Remove("OtpFails_forgotPassword");
            HttpContext.Session.Remove("ResetVerifiedFor");
            var otpRequest = new OtpRequest
            {
                Email = email,
                OtpCode = otpCode,
                Purpose = "forgotPassword",
                Status = "Active",
                CreatedAt = DateTime.Now,
                ExpiresAt = DateTime.Now.AddMinutes(2)
            };
            _Context.OtpRequests.Add(otpRequest);
            _Context.SaveChanges();

            if (!TrySendOtp(email, "إعادة تعيين كلمة المرور", "يرجى استخدام الكود التالي لإتمام العملية:", otpCode))
            {
                ViewBag.Error = EmailSendFailed;
                return View();
            }

            // Keep the email in the session to know whose password is being reset
            HttpContext.Session.SetString("ResetEmail", email);

            return RedirectToAction("VerifyOTP");
        }

        public IActionResult VerifyOTP() => View();

        [HttpPost, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public IActionResult VerifyOTP(string enteredCode)
        {
            var email = HttpContext.Session.GetString("ResetEmail");
            if (string.IsNullOrEmpty(email))
                return RedirectToAction("ForgotPassword");

            var otpRecord = _Context.OtpRequests
                .FirstOrDefault(o => o.Email == email
                                  && o.Purpose == "forgotPassword"
                                  && o.Status == "Active");

            if (otpRecord == null)
            {
                ViewBag.Error = "لم يتم إرسال كود أو انتهت صلاحيته";
                return View();
            }

            if (DateTime.Now > otpRecord.ExpiresAt)
            {
                otpRecord.Status = "Expired";
                _Context.SaveChanges();
                _Context.OtpRequests.Remove(otpRecord);
                _Context.SaveChanges();

                ViewBag.Error = "انتهت صلاحية الكود، اطلب كوداً جديداً";
                return View();
            }

            if (enteredCode != otpRecord.OtpCode)
            {
                ViewBag.Error = RegisterFailedOtp(otpRecord)
                    ? "تجاوزت عدد المحاولات المسموح، اطلب كوداً جديداً"
                    : "الكود غير صحيح، حاول مرة أخرى";
                return View();
            }
            HttpContext.Session.Remove("OtpFails_forgotPassword");

            otpRecord.Status = "Used";
            _Context.SaveChanges();
            _Context.OtpRequests.Remove(otpRecord);
            _Context.SaveChanges();

            // The verified flag is tied to the exact verified email and kept separate from the change-password flag.
            // With one shared flag, a user could verify with their own code and reset another email's password
            HttpContext.Session.SetString("ResetVerifiedFor", email);
            return RedirectToAction("ResetPassword");
        }

        // The email verified through forgot-password, or null
        private string? VerifiedResetEmail()
        {
            var email = HttpContext.Session.GetString("ResetEmail");
            var verified = HttpContext.Session.GetString("ResetVerifiedFor");
            return !string.IsNullOrEmpty(email) && email == verified ? email : null;
        }

        public IActionResult ResetPassword()
        {
            if (VerifiedResetEmail() == null)
                return RedirectToAction("ForgotPassword");
            return View();
        }

        [HttpPost]
        public IActionResult ResetPassword(string newPassword)
        {
            var email = VerifiedResetEmail();
            if (email == null) return RedirectToAction("ForgotPassword");

            var passwordError = PasswordPolicy.Validate(newPassword);
            if (passwordError != null)
            {
                ViewBag.Error = passwordError;
                return View();
            }

            var account = FindAccountByEmail(email);
            if (account != null) SetNewPassword(account, newPassword);

            HttpContext.Session.Remove("ResetEmail");
            HttpContext.Session.Remove("ResetVerifiedFor");

            // TempData, not ViewBag: the message must survive the redirect to the login page
            TempData["Success"] = "تم تغيير كلمة المرور بنجاح، سجّل دخول بالكلمة الجديدة";
            return RedirectToAction("Login");
        }



        // --- CHANGE PASSWORD (signed-in user) ---
        [HttpPost, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public IActionResult SendChangePasswordOTP()
        {
            // Email comes from the database, not the session, in case it changed after sign-in
            var (_, email) = CurrentAccount();
            if (string.IsNullOrEmpty(email)) return RedirectToAction("Login");

            // Remove older OTPs for the same email and purpose
            var oldOtps = _Context.OtpRequests
                .Where(o => o.Email == email && o.Purpose == "changePassword")
                .ToList();
            _Context.OtpRequests.RemoveRange(oldOtps);

            string otpCode = NewOtpCode();
            HttpContext.Session.Remove("OtpFails_changePassword");
            HttpContext.Session.Remove("ChangeVerifiedFor");
            var otpRequest = new OtpRequest
            {
                Email = email,
                OtpCode = otpCode,
                Purpose = "changePassword",
                Status = "Active",
                CreatedAt = DateTime.Now,
                ExpiresAt = DateTime.Now.AddMinutes(10)
            };
            _Context.OtpRequests.Add(otpRequest);
            _Context.SaveChanges();

            if (!TrySendOtp(email, "تغيير كلمة المرور", "يرجى استخدام الكود التالي لتغيير كلمة المرور:", otpCode))
            {
                ViewBag.Error = EmailSendFailed;
                return View("VerifyOTPChange");
            }

            return RedirectToAction("VerifyOTPChange");
        }

        public IActionResult VerifyOTPChange() => View();

        [HttpPost, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public IActionResult VerifyOTPChange(string enteredCode)
        {
            var (_, email) = CurrentAccount();
            if (string.IsNullOrEmpty(email)) return RedirectToAction("Login");

            var otpRecord = _Context.OtpRequests
                .FirstOrDefault(o => o.Email == email
                                  && o.Purpose == "changePassword"
                                  && o.Status == "Active");

            if (otpRecord == null)
            {
                ViewBag.Error = "لم يتم إرسال كود أو انتهت صلاحيته";
                return View();
            }

            if (DateTime.Now > otpRecord.ExpiresAt)
            {
                otpRecord.Status = "Expired";
                _Context.SaveChanges();
                _Context.OtpRequests.Remove(otpRecord);
                _Context.SaveChanges();

                ViewBag.Error = "انتهت صلاحية الكود، اطلب كوداً جديداً";
                return View();
            }

            if (enteredCode != otpRecord.OtpCode)
            {
                ViewBag.Error = RegisterFailedOtp(otpRecord)
                    ? "تجاوزت عدد المحاولات المسموح، اطلب كوداً جديداً"
                    : "الكود غير صحيح، حاول مرة أخرى";
                return View();
            }
            HttpContext.Session.Remove("OtpFails_changePassword");

            otpRecord.Status = "Used";
            _Context.SaveChanges();
            _Context.OtpRequests.Remove(otpRecord);
            _Context.SaveChanges();

            // Tied to the signed-in account (role + id) and separate from the forgot-password flag
            HttpContext.Session.SetString("ChangeVerifiedFor", CurrentAccountKey());
            return RedirectToAction("ResetPasswordChange");
        }

        private bool ChangeVerified() =>
            HttpContext.Session.GetString("ChangeVerifiedFor") is { } key && key == CurrentAccountKey();

        public IActionResult ResetPasswordChange()
        {
            if (!ChangeVerified())
                return RedirectToAction("Login");
            return View();
        }

        [HttpPost]
        public IActionResult ResetPasswordChange(string newPassword)
        {
            if (!ChangeVerified())
                return RedirectToAction("Login");

            var (account, _) = CurrentAccount();
            if (account == null) return RedirectToAction("Login");

            var passwordError = PasswordPolicy.Validate(newPassword);
            if (passwordError != null)
            {
                ViewBag.Error = passwordError;
                return View();
            }

            SetNewPassword(account, newPassword, currentSession: true);

            HttpContext.Session.Remove("ChangeVerifiedFor");
            HttpContext.Session.Remove("MustChangePassword");

            var role = HttpContext.Session.GetString("Role");
            TempData["PasswordChanged"] = "تم تغيير كلمة المرور بنجاح";

            if (role == "stationAdmin") return RedirectToAction("Profile", "StationAdmin");
            if (role == "owner") return RedirectToAction("Index", "Owner");
            if (role == "staff") return RedirectToAction("Index", "Staff");
            if (role == "customer") return RedirectToAction("Profile", "Customer");
            return RedirectToAction("Login");
        }

        // --- FORCE CHANGE PASSWORD (first sign-in with a temporary password, all roles) ---
        public IActionResult ForceChangePassword()
        {
            if (HttpContext.Session.GetString("MustChangePassword") != "true")
                return RedirectToAction("Login");
            return View();
        }

        [HttpPost]
        public IActionResult ForceChangePassword(string newPassword, string confirmPassword)
        {
            if (HttpContext.Session.GetString("MustChangePassword") != "true")
                return RedirectToAction("Login");

            var (account, _) = CurrentAccount();
            if (account == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login");
            }

            string? error = PasswordPolicy.Validate(newPassword);
            if (error == null && newPassword != confirmPassword)
                error = "كلمتا المرور غير متطابقتين";
            if (error == null && BCrypt.Net.BCrypt.Verify(newPassword, account.Password))
                error = "اختر كلمة مرور مختلفة عن المؤقتة";
            if (error != null)
            {
                ViewBag.Error = error;
                return View();
            }

            SetNewPassword(account, newPassword, currentSession: true);
            HttpContext.Session.Remove("MustChangePassword");

            return HttpContext.Session.GetString("Role") switch
            {
                "owner" => RedirectToAction("Index", "Owner"),
                "stationAdmin" => RedirectToAction("Index", "StationAdmin"),
                "staff" => RedirectToAction("Index", "Staff"),
                _ => RedirectToAction("Index", "Customer")
            };
        }

        // Emails are unique across all tables, so this returns one account or null
        private ILoginAccount? FindAccountByEmail(string? email)
        {
            if (string.IsNullOrEmpty(email)) return null;
            return (ILoginAccount?)_Context.Owners.FirstOrDefault(u => u.Email == email)
                ?? (ILoginAccount?)_Context.StationAdmins.FirstOrDefault(u => u.Email == email)
                ?? (ILoginAccount?)_Context.Staff.FirstOrDefault(u => u.Email == email)
                ?? _Context.Customers.FirstOrDefault(u => u.Email == email);
        }

        // The signed-in account, by role and id from the session (not by email, which can change after sign-in)
        private (ILoginAccount? account, string? email) CurrentAccount()
        {
            var id = HttpContext.Session.GetInt32("UserId");
            if (id == null) return (null, null);
            switch (HttpContext.Session.GetString("Role"))
            {
                case "owner": var o = _Context.Owners.Find(id); return (o, o?.Email);
                case "stationAdmin": var a = _Context.StationAdmins.Find(id); return (a, a?.Email);
                case "staff": var s = _Context.Staff.Find(id); return (s, s?.Email);
                case "customer": var c = _Context.Customers.Find(id); return (c, c?.Email);
                default: return (null, null);
            }
        }

        private string CurrentAccountKey() =>
            $"{HttpContext.Session.GetString("Role")}:{HttpContext.Session.GetInt32("UserId")}";

        // A password chosen by the account owner: clears the temporary-password flag and any lockout
        // currentSession: the session making the change stays signed in; all others are signed out
        private void SetNewPassword(ILoginAccount account, string newPassword, bool currentSession = false)
        {
            account.Password = BCrypt.Net.BCrypt.HashPassword(newPassword);
            account.PasswordVersion++;
            account.MustChangePassword = false;
            account.FailedLoginCount = 0;
            account.LockoutEnd = null;
            account.LastFailedLogin = null;
            _Context.SaveChanges();
            if (currentSession) HttpContext.Session.SetInt32("PwVer", account.PasswordVersion);
        }

        // --- LOGOUT ---
        [HttpPost]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }


        // --- PRIVATE HELPER ---
        private IActionResult SetSessionAndRedirect(int id, string name, string role, string email)
        {
            // Start from a clean session: nothing carries over (like ResetEmail or verification flags)
            HttpContext.Session.Clear();
            HttpContext.Session.SetInt32("UserId", id);
            HttpContext.Session.SetString("UserName", name);
            HttpContext.Session.SetString("UserEmail", email);
            HttpContext.Session.SetString("Role", role);

            if (role == "customer") return RedirectToAction("Index", "Customer");
            if (role == "staff") return RedirectToAction("Index", "Staff");
            if (role == "owner") return RedirectToAction("Index", "Owner");
            if (role == "stationAdmin") return RedirectToAction("Index", "StationAdmin");

            return RedirectToAction("Login");
        }

    }
}