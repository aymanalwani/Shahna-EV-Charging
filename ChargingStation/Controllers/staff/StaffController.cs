using ChargingStation.Helpers;
using ChargingStation.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace ChargingStation.Controllers.staff
{
    [SessionAuthorization("staff")]
    public class StaffController : BaseController
    {
        private readonly ChargingStationContext _context;

        private static readonly string[] AllowedPhotoExt = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxPhotoBytes = 5 * 1024 * 1024; // 5MB

        // Checks the file's first bytes (magic bytes) so another file type renamed to .jpg is rejected
        private static bool IsRealImage(IFormFile file)
        {
            using var s = file.OpenReadStream();
            var h = new byte[12];
            if (s.Read(h, 0, 12) < 12) return false;
            bool jpg = h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;
            bool png = h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47;
            bool webp = h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F'
                     && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P';
            return jpg || png || webp;
        }

        public StaffController(ChargingStationContext context)
        {
            _context = context;
        }

        //DASHBOARD
        public IActionResult Index()
        {
            var staffId = HttpContext.Session.GetInt32("UserId");
            var staff = _context.Staff.Find(staffId);
            if (staff == null) return RedirectToAction("Login", "Account");

            var stationId = staff.StationId;

            ViewBag.StationName = _context.Stations
                .FirstOrDefault(s => s.StationId == stationId)?.StationName;

            ViewBag.ActiveSessionsCount = _context.ChargingSessions
                .Count(s => s.StationId == stationId && s.SessionStatus == "InProgress");

            ViewBag.TodaySessionsCount = _context.ChargingSessions
                .Count(s => s.StaffId == staffId && s.SessionStatus == "Completed"
                    && s.EndTime.HasValue && s.EndTime.Value.Date == DateTime.Today);

            ViewBag.TodayKwh = _context.ChargingSessions
                .Where(s => s.StaffId == staffId && s.SessionStatus == "Completed"
                    && s.EndTime.HasValue && s.EndTime.Value.Date == DateTime.Today)
                .Sum(s => s.KWhConsumed) ?? 0;

            ViewBag.TodayRevenue = _context.ChargingSessions
                .Where(s => s.StaffId == staffId && s.SessionStatus == "Completed"
                    && s.EndTime.HasValue && s.EndTime.Value.Date == DateTime.Today)
                .Sum(s => s.TotalPrice) ?? 0;

            return View("~/Views/Staff/Dashboard/Index.cshtml");
        }

        //START SESSION
        [HttpGet]
        public IActionResult StartSession()
        {
            return View("~/Views/Staff/Sessions/StartSession.cshtml");
        }

        [HttpPost]
        public IActionResult StartSession(string plateNumber)
        {
            var staffId = HttpContext.Session.GetInt32("UserId");
            var staff = _context.Staff.Find(staffId);

            if (staff == null || staff.StationId == null)
            {
                ViewBag.Error = "حدث خطأ، الموظف غير مرتبط بمحطة";
                return View("~/Views/Staff/Sessions/StartSession.cshtml");
            }

            if (string.IsNullOrWhiteSpace(plateNumber))
            {
                ViewBag.Error = "يرجى إدخال رقم لوحة السيارة";
                return View("~/Views/Staff/Sessions/StartSession.cshtml");
            }

            plateNumber = plateNumber.Trim();

            if (!InputCheck.PlatePattern.IsMatch(plateNumber))
            {
                ViewBag.Error = InputCheck.PlateMessage;
                return View("~/Views/Staff/Sessions/StartSession.cshtml");
            }

            var customer = _context.Customers.FirstOrDefault(c => c.PlateNumber == plateNumber);

            if (customer == null)
                return RedirectToAction("CreateCustomer", new { plateNumber = plateNumber });

            // A car can't charge at two stations at once, so check all stations
            var activeSession = _context.ChargingSessions
                .Include(s => s.Station)
                .FirstOrDefault(s => s.CustomerId == customer.CustomerId && s.SessionStatus == "InProgress");

            if (activeSession != null)
            {
                ViewBag.Error = activeSession.StationId == staff.StationId
                    ? "يوجد جلسة شحن جارية لهذه السيارة بالفعل"
                    : $"يوجد جلسة شحن جارية لهذه السيارة في محطة {activeSession.Station?.StationName}";
                return View("~/Views/Staff/Sessions/StartSession.cshtml");
            }

            var session = new ChargingSession
            {
                StaffId = staffId,
                CustomerId = customer.CustomerId,
                StationId = staff.StationId,
                StartTime = DateTime.Now,
                SessionStatus = "InProgress"
            };

            _context.ChargingSessions.Add(session);
            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateException)
            {
                // UQ_ChargingSession_InProgress: another request started a session for this car after the check above
                ViewBag.Error = "يوجد جلسة شحن جارية لهذه السيارة بالفعل";
                return View("~/Views/Staff/Sessions/StartSession.cshtml");
            }

            TempData["Success"] = $"تم بدء جلسة الشحن للعميل {customer.Name} بنجاح";
            return RedirectToAction("ActiveSessions");
        }

        //CREATE NEW CUSTOMER
        [HttpGet]
        public IActionResult CreateCustomer(string plateNumber)
        {
            ViewBag.PlateNumber = plateNumber;
            return View("~/Views/Staff/Sessions/CreateCustomer.cshtml");
        }

        [HttpPost]
        public IActionResult CreateCustomer(string name, string? phone, string? email, string plateNumber)
        {
            var staffId = HttpContext.Session.GetInt32("UserId");
            var staff = _context.Staff.Find(staffId);

            if (staff == null || staff.StationId == null)
            {
                ViewBag.Error = "حدث خطأ، الموظف غير مرتبط بمحطة";
                ViewBag.PlateNumber = plateNumber;
                return View("~/Views/Staff/Sessions/CreateCustomer.cshtml");
            }

            plateNumber = plateNumber?.Trim().ToUpper() ?? "";

            email = email?.Trim();
            // Same format as Start Session: a plate in any other format would save but never be found, so the customer couldn't charge
            string? inputError = !InputCheck.PlatePattern.IsMatch(plateNumber) ? InputCheck.PlateMessage
                : _context.Customers.Any(c => c.PlateNumber == plateNumber) ? "رقم اللوحة مسجل مسبقاً"
                : InputCheck.Text(name, "الاسم", 100) ?? InputCheck.Phone(phone)
                  ?? AccountUniqueness.EmailError(_context, email);
            if (inputError != null)
            {
                ViewBag.Error = inputError;
                ViewBag.PlateNumber = plateNumber;
                return View("~/Views/Staff/Sessions/CreateCustomer.cshtml");
            }

            if (!string.IsNullOrWhiteSpace(phone) && _context.Customers.Any(c => c.Phone == phone))
            {
                ViewBag.Error = "رقم الهاتف مسجل مسبقاً";
                ViewBag.PlateNumber = plateNumber;
                return View("~/Views/Staff/Sessions/CreateCustomer.cshtml");
            }

            // Secure random temporary password, shown to the staff member once to hand to the customer
            var tempPassword = PasswordPolicy.GenerateTemporary();

            var customer = new ChargingStation.Models.Customer
            {
                Name = name,
                Phone = string.IsNullOrWhiteSpace(phone) ? null : phone,
                Email = string.IsNullOrWhiteSpace(email) ? null : email,
                Password = BCrypt.Net.BCrypt.HashPassword(tempPassword),
                PlateNumber = plateNumber,
                MustChangePassword = true // Staff saw the password, so the customer must change it on first sign-in
            };

            _context.Customers.Add(customer);
            _context.SaveChanges();

            var session = new ChargingSession
            {
                StaffId = staffId,
                CustomerId = customer.CustomerId,
                StationId = staff.StationId,
                StartTime = DateTime.Now,
                SessionStatus = "InProgress"
            };

            _context.ChargingSessions.Add(session);
            _context.SaveChanges();

            TempData["Success"] = $"تم إنشاء حساب العميل {customer.Name} وبدء جلسة الشحن بنجاح";
            TempData["NewCustomerName"] = customer.Name;
            TempData["NewCustomerLogin"] = customer.Email ?? "";
            TempData["NewCustomerPassword"] = tempPassword;
            return RedirectToAction("ActiveSessions");
        }

        //ACTIVE SESSIONS
        public IActionResult ActiveSessions()
        {
            var staffId = HttpContext.Session.GetInt32("UserId");
            var staff = _context.Staff.Find(staffId);
            if (staff == null) return RedirectToAction("Index");

            var sessions = _context.ChargingSessions
                .Include(s => s.Customer)
                .Where(s => s.StationId == staff.StationId && s.SessionStatus == "InProgress")
                .OrderByDescending(s => s.StartTime)
                .ToList();

            return View("~/Views/Staff/Sessions/ActiveSessions.cshtml", sessions);
        }

        //SESSION DETAILS
        public IActionResult SessionDetails(int id)
        {
            var staffId = HttpContext.Session.GetInt32("UserId");
            var staff = _context.Staff.Find(staffId);
            if (staff == null) return RedirectToAction("ActiveSessions");

            var session = _context.ChargingSessions
                .Include(s => s.Customer)
                .Include(s => s.Station)
                .FirstOrDefault(s => s.SessionId == id && s.StationId == staff.StationId);

            if (session == null) return NotFound();
            if (session.SessionStatus != "InProgress") return RedirectToAction("ActiveSessions");

            return View("~/Views/Staff/Sessions/SessionDetails.cshtml", session);
        }

        //END SESSION
        [HttpPost]
        public IActionResult EndSession(int sessionId, decimal? kWhConsumed, IFormFile? meterPhoto)
        {
            var staffId = HttpContext.Session.GetInt32("UserId");
            var staff = _context.Staff.Find(staffId);
            if (staff == null) return RedirectToAction("ActiveSessions");

            var session = _context.ChargingSessions
                .Include(s => s.Station)
                .Include(s => s.Customer)
                .FirstOrDefault(s => s.SessionId == sessionId && s.StationId == staff.StationId);

            if (session == null || session.SessionStatus != "InProgress")
                return RedirectToAction("ActiveSessions");

            // ===== Required fields =====
            // Sane upper bound: a huge typo would overflow the column and the points calculation
            if (kWhConsumed == null || kWhConsumed <= 0 || kWhConsumed > MaxKwhPerSession)
            {
                ViewBag.Error = $"يرجى إدخال كمية الطاقة المسحوبة (kWh) بين 0 و {MaxKwhPerSession}";
                return View("~/Views/Staff/Sessions/SessionDetails.cshtml", session);
            }

            if (meterPhoto == null || meterPhoto.Length == 0)
            {
                ViewBag.Error = "يرجى إرفاق صورة عداد ماكينة الشحن قبل إنهاء الجلسة";
                return View("~/Views/Staff/Sessions/SessionDetails.cshtml", session);
            }

            // ===== Save meter photo =====
            // Outside wwwroot so it can't be opened by direct URL
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "App_Data", "meters");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var fileExtension = Path.GetExtension(meterPhoto.FileName).ToLowerInvariant();
            if (!AllowedPhotoExt.Contains(fileExtension) || meterPhoto.Length > MaxPhotoBytes || !IsRealImage(meterPhoto))
            {
                ViewBag.Error = "الصورة غير صالحة: JPG أو PNG أو WEBP فقط، وأقل من 5MB";
                return View("~/Views/Staff/Sessions/SessionDetails.cshtml", session);
            }
            // ===== Claim the session =====
            // A single UPDATE: only one request can move it out of InProgress.
            // If End is pressed twice, the second request finds it completed and stops, so points aren't awarded twice.
            // Everything runs in a transaction: any later error rolls the claim back.
            using var tx = _context.Database.BeginTransaction();
            int claimed = _context.ChargingSessions
                .Where(s => s.SessionId == session.SessionId && s.SessionStatus == "InProgress")
                .ExecuteUpdate(s => s.SetProperty(x => x.SessionStatus, "Completed"));
            if (claimed == 0) return RedirectToAction("ActiveSessions");

            // Random file name instead of a guessable one from session id and time
            var fileName = $"session_{sessionId}_{Guid.NewGuid():N}{fileExtension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                meterPhoto.CopyTo(stream);
            }

            session.MeterPhotoPath = "App_Data/meters/" + fileName;
            try
            {

            // ===== Price =====
            var endTime = DateTime.Now;
            var startTime = session.StartTime ?? endTime;

            var slots = _context.PricingSchedules
                .Where(p => p.StationId == session.StationId
                         && p.EffectiveDate <= DateOnly.FromDateTime(endTime))
                .ToList();

            var happyHours = _context.HappyHours
                .Where(h => h.StationId == session.StationId && h.IsActive == true)
                .ToList();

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

            // Energy is split by time; each part is priced at the period active then
            double totalSeconds = (endTime - startTime).TotalSeconds;
            decimal totalPrice = 0;
            decimal weightedPrice = 0; // Sum of (part price x happy-hour multiplier at that time)
            for (int i = 0; i < cuts.Count - 1; i++)
            {
                var mid = cuts[i] + (cuts[i + 1] - cuts[i]) / 2;
                var midDate = DateOnly.FromDateTime(mid);
                var midTime = TimeOnly.FromDateTime(mid);
                var slot = slots
                    .Where(p => p.EffectiveDate <= midDate && TimeRange.Contains(p.StartTime, p.EndTime, midTime))
                    .OrderByDescending(p => p.EffectiveDate)
                    .FirstOrDefault();
                decimal price = slot?.PricePerKwh ?? session.Station!.KWhPrice;
                decimal share = totalSeconds > 0
                    ? (decimal)((cuts[i + 1] - cuts[i]).TotalSeconds / totalSeconds)
                    : 1m;
                decimal segmentPrice = kWhConsumed.Value * share * price;
                totalPrice += segmentPrice;

                string midDow = mid.DayOfWeek.ToString();
                var happyHour = happyHours.FirstOrDefault(h => TimeRange.Contains(h.StartTime, h.EndTime, midTime)
                                                            && (h.DayOfWeek == null || h.DayOfWeek == midDow));
                weightedPrice += segmentPrice * (happyHour?.PointsMultiplier ?? 1m);
            }

            totalPrice = Math.Round(totalPrice, 3);

            // ===== Points =====
            int pointsPerDinar = _context.SystemSettings.Select(s => s.PointsPerDinar).FirstOrDefault();
            if (pointsPerDinar == 0) pointsPerDinar = 0;
            // Each part earns points with the happy-hour multiplier active then
            int basePoints = (int)(weightedPrice * pointsPerDinar);

            var loyalty = _context.LoyaltyPrograms
                .FirstOrDefault(l => l.CustomerId == session.CustomerId);

            string currentTier = loyalty?.CurrentTier ?? "Bronze";
            var tierConfig = _context.TierConfigs
                .FirstOrDefault(t => t.TierName == currentTier);

            int bonusPoints = tierConfig?.BonusPoints ?? 0;
            int totalPoints = basePoints + bonusPoints;

            // ===== Update session =====
            session.EndTime = endTime;
            session.KWhConsumed = kWhConsumed;
            session.TotalPrice = totalPrice;
            session.PointsEarned = totalPoints;
            session.SessionStatus = "Completed";

            // ===== Update LoyaltyProgram =====
            if (loyalty != null)
            {
                // Increment in the database (not a value computed here): if the customer redeems at the same moment,
                // both the deduction and the increment apply and neither overwrites the other
                _context.LoyaltyPrograms
                    .Where(l => l.LoyaltyId == loyalty.LoyaltyId)
                    .ExecuteUpdate(s => s
                        .SetProperty(l => l.TotalPoints, l => (l.TotalPoints ?? 0) + totalPoints)
                        .SetProperty(l => l.LifetimePoints, l => (l.LifetimePoints ?? 0) + totalPoints)
                        .SetProperty(l => l.LastUpdated, DateTime.Now));
                _context.Entry(loyalty).Reload();
            }
            else
            {
                loyalty = new LoyaltyProgram
                {
                    CustomerId = session.CustomerId,
                    TotalPoints = totalPoints,
                    LifetimePoints = totalPoints,
                    CurrentTier = "Bronze",
                    LastUpdated = DateTime.Now
                };
                _context.LoyaltyPrograms.Add(loyalty);
            }

            var allTiers = _context.TierConfigs
                .OrderByDescending(t => t.MinPoints)
                .ToList();

            var newTier = allTiers.FirstOrDefault(t => t.MinPoints <= (loyalty.LifetimePoints ?? 0));
            if (newTier != null) loyalty.CurrentTier = newTier.TierName;

            _context.SaveChanges();
            tx.Commit();
            }
            catch
            {
                // The transaction rolls back on its own, but the photo must be deleted so it isn't orphaned
                System.IO.File.Delete(filePath);
                throw;
            }
            return RedirectToAction("ActiveSessions");
        }

        private const decimal MaxKwhPerSession = 1000;

        //PROFILE
        public IActionResult Profile()
        {
            var staffId = HttpContext.Session.GetInt32("UserId");
            var staff = _context.Staff.Find(staffId);
            if (staff == null) return RedirectToAction("Index");
            return View("~/Views/Staff/Profile/Profile.cshtml", staff);
        }

        [HttpPost]
        public IActionResult Profile(string name, string? phone)
        {
            var staffId = HttpContext.Session.GetInt32("UserId");
            var staff = _context.Staff.Find(staffId);
            if (staff == null) return RedirectToAction("Index");

            if ((InputCheck.Text(name, "الاسم", 100) ?? InputCheck.Phone(phone)) is { } inputError)
            {
                ViewBag.Error = inputError;
                return View("~/Views/Staff/Profile/Profile.cshtml", staff);
            }
            if (!string.IsNullOrWhiteSpace(phone) && _context.Staff.Any(s => s.Phone == phone && s.StaffId != staff.StaffId))
            {
                ViewBag.Error = ChargingStation.Helpers.AccountUniqueness.PhoneTakenMessage;
                return View("~/Views/Staff/Profile/Profile.cshtml", staff);
            }

            staff.Name = name;
            staff.Phone = phone;
            _context.SaveChanges();

            HttpContext.Session.SetString("UserName", name);
            ViewBag.CurrentUserName = name;
            ViewBag.Success = "تم تحديث البيانات بنجاح";
            return View("~/Views/Staff/Profile/Profile.cshtml", staff);
        }
    }
}