using ChargingStation.Helpers;
using ChargingStation.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChargingStation.Controllers.StationAdmin
{
    [SessionAuthorization("stationAdmin")]
    public class StationAdminController : BaseController
    {
        private readonly ChargingStationContext _context;

        public StationAdminController(ChargingStationContext context)
        {
            _context = context;
        }

        //DASHBOARD
        public IActionResult Index()
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var station = _context.Stations.FirstOrDefault(s => s.AdminId == adminId && s.IsActive);
            if (station == null)
            {
                // Admin without an active station (none assigned yet, or it was disabled): same page with zeros and a notice
                ViewBag.NoStation = true;
                ViewBag.TotalSessions = 0;
                ViewBag.TotalRevenue = 0m;
                ViewBag.TotalStaff = _context.Staff.Count(s => s.AdminId == adminId && s.IsActive);
                ViewBag.TotalReviews = 0;
                return View("Dashboard/Index");
            }

            ViewBag.StationName = station.StationName;
            ViewBag.TotalSessions = _context.ChargingSessions
                .Count(s => s.StationId == station.StationId && s.SessionStatus == "Completed");
            ViewBag.TotalRevenue = _context.ChargingSessions
                .Where(s => s.StationId == station.StationId && s.SessionStatus == "Completed")
                .Sum(s => s.TotalPrice);
            ViewBag.TotalStaff = _context.Staff.Count(s => s.AdminId == adminId && s.IsActive);
            ViewBag.TotalReviews = _context.Reviews.Count(r => r.StationId == station.StationId);
            ViewBag.Daily = DailyTotals.Last(_context.ChargingSessions.Where(s => s.StationId == station.StationId), DateTime.Today);

            return View("Dashboard/Index");
        }

        //HAPPY HOUR
        public IActionResult Offers()
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var station = _context.Stations.FirstOrDefault(s => s.AdminId == adminId && s.IsActive);
            if (station == null) return View("Offers/Offers", new List<HappyHour>());

            var offers = _context.HappyHours
                .Where(h => h.StationId == station.StationId)
                .ToList();
            return View("Offers/Offers", offers);
        }

        public IActionResult AddOffer()
        {
            return View("Offers/AddOffer");
        }

        [HttpPost]
        public IActionResult AddOffer(HappyHour offer)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var station = _context.Stations.FirstOrDefault(s => s.AdminId == adminId && s.IsActive);
            if (station == null) return RedirectToAction("Offers");

            // A negative multiplier gives negative points; above 99.9 overflows the column
            string? error = offer.StartTime == offer.EndTime ? "وقت البداية والنهاية لازم يكونوا مختلفين"
                : InputCheck.Range(offer.PointsMultiplier ?? 0, "مضاعف النقاط", 1, 10)
                ?? (offer.DayOfWeek != null && !Enum.TryParse<DayOfWeek>(offer.DayOfWeek, out _) ? "يوم الأسبوع غير صحيح" : null);
            if (error != null)
            {
                ViewBag.Error = error;
                return View("Offers/AddOffer", offer);
            }

            offer.HappyHourId = 0; // The database assigns the id, not the form
            offer.StationId = station.StationId;
            offer.IsActive = true;
            _context.HappyHours.Add(offer);
            _context.SaveChanges();
            return RedirectToAction("Offers");
        }

        [HttpPost]
        public IActionResult ToggleOffer(int id)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var offer = _context.HappyHours.FirstOrDefault(h => h.HappyHourId == id && h.Station!.AdminId == adminId);
            if (offer == null) return NotFound();
            offer.IsActive = !offer.IsActive;
            _context.SaveChanges();
            return RedirectToAction("Offers");
        }

        [HttpPost]
        public IActionResult DeleteOffer(int id)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var offer = _context.HappyHours.FirstOrDefault(h => h.HappyHourId == id && h.Station!.AdminId == adminId);
            if (offer == null) return NotFound();
            _context.HappyHours.Remove(offer);
            _context.SaveChanges();
            return RedirectToAction("Offers");
        }

        //REPORTS
        public IActionResult Reports(string period = "monthly")
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var station = _context.Stations.FirstOrDefault(s => s.AdminId == adminId && s.IsActive);
            if (station == null)
            {
                ViewBag.Period = period;
                ViewBag.TotalKwh = 0m;
                ViewBag.TotalRevenue = 0m;
                ViewBag.TotalSessions = 0;
                ViewBag.TotalPointsRedeemed = 0;
                return View("Reports/Reports");
            }

            var periodStart = period == "daily" ? DateTime.Today : new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var periodEnd = period == "daily" ? periodStart.AddDays(1) : periodStart.AddMonths(1);

            // A plain date range (not .Date/.Month) lets SQL Server use IX_ChargingSession_Station_StartTime,
            // and the totals are computed in one SQL query instead of loading every session into memory
            var totals = _context.ChargingSessions
                .Where(s => s.StationId == station.StationId && s.SessionStatus == "Completed"
                         && s.StartTime >= periodStart && s.StartTime < periodEnd)
                .GroupBy(s => 1)
                .Select(g => new
                {
                    Kwh = g.Sum(s => s.KWhConsumed) ?? 0,
                    Revenue = g.Sum(s => s.TotalPrice) ?? 0,
                    Count = g.Count()
                })
                .FirstOrDefault();

            ViewBag.Period = period;
            ViewBag.TotalKwh = totals?.Kwh ?? 0m;
            ViewBag.TotalRevenue = totals?.Revenue ?? 0m;
            ViewBag.TotalSessions = totals?.Count ?? 0;

            // Points spent on coupons in this period by customers of this station
            // (rewards are network-wide, so count customers who charged here)
            var stationCustomerIds = _context.ChargingSessions
                .Where(s => s.StationId == station.StationId)
                .Select(s => s.CustomerId)
                .Distinct();

            ViewBag.TotalPointsRedeemed = _context.CustomerCoupons
                .Where(c => stationCustomerIds.Contains(c.CustomerId) && c.RedeemedDate >= periodStart)
                .Sum(c => (int?)c.Reward!.PointsRequired) ?? 0;

            return View("Reports/Reports");
        }

        //STAFF
        public IActionResult Staff()
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var staffList = _context.Staff
                .Where(s => s.AdminId == adminId && s.IsActive)
                .Include(s => s.Station)
                .ToList();
            ViewBag.InactiveStaff = _context.Staff
                .Where(s => s.AdminId == adminId && !s.IsActive)
                .AsEnumerable()
                .Select(s => (s.StaffId, s.Name, s.Email))
                .ToList();
            return View("Staff/Staff", staffList);
        }

        // Reactivates a disabled staff member
        [HttpPost]
        public IActionResult ReactivateStaff(int id)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var staff = _context.Staff.FirstOrDefault(s => s.StaffId == id && s.AdminId == adminId && !s.IsActive);
            if (staff == null) return NotFound();
            staff.IsActive = true;
            _context.SaveChanges();
            return RedirectToAction("Staff");
        }

        public IActionResult AddStaff()
        {
            return View("Staff/AddStaff");
        }

        [HttpPost]
        public IActionResult AddStaff(ChargingStation.Models.Staff staff)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var station = _context.Stations.FirstOrDefault(s => s.AdminId == adminId && s.IsActive);

            if ((InputCheck.Text(staff.Name, "الاسم", 100) ?? InputCheck.Phone(staff.Phone)
                 ?? AccountUniqueness.EmailError(_context, staff.Email)) is { } inputError)
            {
                ViewBag.Error = inputError;
                return View("Staff/AddStaff", staff);
            }
            if (!string.IsNullOrWhiteSpace(staff.Phone) && _context.Staff.Any(s => s.Phone == staff.Phone))
            {
                ViewBag.Error = AccountUniqueness.PhoneTakenMessage;
                return View("Staff/AddStaff", staff);
            }

            // Random temporary password shown to the admin once; staff must change it on first sign-in
            var tempPassword = PasswordPolicy.GenerateTemporary();
            staff.StaffId = 0; // The database assigns the id, not the form
            staff.AdminId = adminId;
            staff.StationId = station?.StationId;
            staff.Password = BCrypt.Net.BCrypt.HashPassword(tempPassword);
            staff.MustChangePassword = true;
            staff.IsActive = true; // Must be explicit: otherwise EF saves false and the staff member is created disabled
            _context.Staff.Add(staff);
            _context.SaveChanges();

            TempData["NewAccountName"] = staff.Name;
            TempData["NewAccountEmail"] = staff.Email;
            TempData["NewAccountPassword"] = tempPassword;
            return RedirectToAction("Staff");
        }

        public IActionResult EditStaff(int id)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var staffMember = _context.Staff.FirstOrDefault(s => s.StaffId == id && s.AdminId == adminId && s.IsActive);
            if (staffMember == null) return NotFound();
            return View("Staff/EditStaff", staffMember);
        }

        [HttpPost]
        public IActionResult EditStaff(ChargingStation.Models.Staff staff)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var existing = _context.Staff.FirstOrDefault(s => s.StaffId == staff.StaffId && s.AdminId == adminId && s.IsActive);
            if (existing == null) return NotFound();

            if ((InputCheck.Text(staff.Name, "الاسم", 100) ?? InputCheck.Phone(staff.Phone)
                 ?? AccountUniqueness.EmailError(_context, staff.Email, "staff", existing.StaffId)) is { } inputError)
            {
                ViewBag.Error = inputError;
                return View("Staff/EditStaff", existing);
            }
            if (!string.IsNullOrWhiteSpace(staff.Phone) && _context.Staff.Any(s => s.Phone == staff.Phone && s.StaffId != existing.StaffId))
            {
                ViewBag.Error = AccountUniqueness.PhoneTakenMessage;
                return View("Staff/EditStaff", existing);
            }

            existing.Name = staff.Name;
            existing.Email = staff.Email;
            existing.Phone = staff.Phone;

            _context.SaveChanges();
            return RedirectToAction("Staff");
        }

        [HttpPost]
        public IActionResult DeleteStaff(int id)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var staff = _context.Staff.FirstOrDefault(s => s.StaffId == id && s.AdminId == adminId);
            if (staff == null) return NotFound();
            // Open sessions must finish first: once disabled, the staff member can't sign in to close them
            if (_context.ChargingSessions.Any(s => s.StaffId == id && s.SessionStatus == "InProgress"))
            {
                TempData["Error"] = "هالموظف عنده جلسات شحن جارية، لازم تخلص قبل التعطيل";
                return RedirectToAction("Staff");
            }
            // Disable instead of delete: past sessions and reviews are kept, and they can't sign in
            staff.IsActive = false;
            _context.SaveChanges();
            return RedirectToAction("Staff");
        }
        // Session meter photo, only for the admin of the station where it happened
        public IActionResult MeterPhoto(int id)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var photoPath = _context.ChargingSessions
                .Where(s => s.SessionId == id && s.Station!.AdminId == adminId)
                .Select(s => s.MeterPhotoPath)
                .FirstOrDefault();
            if (string.IsNullOrEmpty(photoPath)) return NotFound();

            // GetFileName blocks path tricks and works with both old (/uploads/meters/...) and new paths
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "App_Data", "meters", Path.GetFileName(photoPath));
            if (!System.IO.File.Exists(fullPath)) return NotFound();

            var contentType = Path.GetExtension(fullPath).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            };
            return PhysicalFile(fullPath, contentType);
        }

        public IActionResult StaffLog(int id, DateOnly? date)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");

            var staffMember = _context.Staff
                .FirstOrDefault(s => s.StaffId == id && s.AdminId == adminId);

            if (staffMember == null) return NotFound();

            var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today);

            var sessions = _context.ChargingSessions
                .Include(s => s.Customer)
                .Where(s => s.StaffId == id
                    && s.SessionStatus == "Completed"
                    && s.EndTime.HasValue
                    && DateOnly.FromDateTime(s.EndTime.Value) == selectedDate)
                .OrderByDescending(s => s.EndTime)
                .ToList();

            ViewBag.StaffId = id;
            ViewBag.StaffName = staffMember.Name;
            ViewBag.SelectedDate = selectedDate.ToString("yyyy-MM-dd");
            ViewBag.TotalSessions = sessions.Count;
            ViewBag.TotalKwh = sessions.Sum(s => s.KWhConsumed) ?? 0;
            ViewBag.TotalRevenue = sessions.Sum(s => s.TotalPrice) ?? 0;
            ViewBag.TotalPoints = sessions.Sum(s => s.PointsEarned) ?? 0;

            return View("Staff/StaffLog", sessions);
        }

        //PRICING SCHEDULE

        public IActionResult Pricing()
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var station = _context.Stations.FirstOrDefault(s => s.AdminId == adminId && s.IsActive);
            if (station == null) return View("Pricing/Pricing", new List<PricingSchedule>());

            // Show today's pricing, or the latest available day if today has none
            var today = DateOnly.FromDateTime(DateTime.Today);
            var latestDate = _context.PricingSchedules
                .Where(p => p.StationId == station.StationId && p.EffectiveDate <= today)
                .OrderByDescending(p => p.EffectiveDate)
                .Select(p => p.EffectiveDate)
                .FirstOrDefault();

            var schedules = latestDate != default
                ? _context.PricingSchedules
                    .Where(p => p.StationId == station.StationId && p.EffectiveDate == latestDate)
                    .OrderBy(p => p.StartTime)
                    .ToList()
                : new List<PricingSchedule>();

            ViewBag.DisplayDate = latestDate != default ? latestDate.ToString("yyyy-MM-dd") : "لا توجد تسعيرة";
            ViewBag.DefaultPrice = station.KWhPrice;
            ViewBag.StationId = station.StationId;
            return View("Pricing/Pricing", schedules);
        }

        public IActionResult AddPricing()
        {
            return View("Pricing/AddPricing");
        }

        [HttpPost]
        public IActionResult AddPricing(List<PricingSchedule> slots, DateOnly effectiveDate)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var station = _context.Stations.FirstOrDefault(s => s.AdminId == adminId && s.IsActive);
            if (station == null) return RedirectToAction("Pricing");

            // ===== Validate periods =====
            string? error = null;
            if (slots == null || slots.Count == 0)
                error = "لازم تضيف فترة وحدة على الأقل";
            else if (slots.Any(s => s.StartTime == s.EndTime))
                error = "وقت البداية والنهاية لازم يكونوا مختلفين";
            else if (effectiveDate == default)
                error = "لازم تختار تاريخ التسعيرة";
            else if (slots.Select(s => InputCheck.Range(s.PricePerKwh, "السعر", 0.01m, 100m)).FirstOrDefault(e => e != null) is { } priceError)
                error = priceError;
            else if (slots.Select(s => InputCheck.Text(s.Label, "اسم الفترة", 50, required: false)).FirstOrDefault(e => e != null) is { } labelError)
                error = labelError;
            else
            {
                for (int i = 0; i < slots.Count && error == null; i++)
                    for (int j = i + 1; j < slots.Count && error == null; j++)
                        if (TimeRange.Overlaps(slots[i].StartTime, slots[i].EndTime, slots[j].StartTime, slots[j].EndTime))
                            error = $"الفترة {slots[i].StartTime:HH\\:mm}–{slots[i].EndTime:HH\\:mm} متداخلة مع {slots[j].StartTime:HH\\:mm}–{slots[j].EndTime:HH\\:mm}";
            }
            if (error != null)
            {
                ViewBag.Error = error;
                return View("Pricing/AddPricing");
            }

            // Replace any existing pricing for the same day
            var existing = _context.PricingSchedules
                .Where(p => p.StationId == station.StationId && p.EffectiveDate == effectiveDate)
                .ToList();
            _context.PricingSchedules.RemoveRange(existing);

            foreach (var slot in slots!)
            {
                slot.PriceId = 0; // The database assigns the id, not the form
                slot.StationId = station.StationId;
                slot.EffectiveDate = effectiveDate;
                _context.PricingSchedules.Add(slot);
            }

            // Set the default price from the first regular-time period, used as the fallback
            // (only for pricing already in effect: a future date doesn't change today's price)
            var normalSlot = slots.FirstOrDefault(s => s.Label == "وقت عادي");
            if (normalSlot != null && effectiveDate <= DateOnly.FromDateTime(DateTime.Today))
            {
                station.KWhPrice = normalSlot.PricePerKwh;
            }

            _context.SaveChanges();
            return RedirectToAction("Pricing");
        }

        [HttpPost]
        public IActionResult DeletePricingSlot(int id)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var slot = _context.PricingSchedules.FirstOrDefault(p => p.PriceId == id && p.Station.AdminId == adminId);
            if (slot == null) return NotFound();
            _context.PricingSchedules.Remove(slot);
            _context.SaveChanges();
            return RedirectToAction("Pricing");
        }

        //REVIEWS
        public IActionResult Reviews()
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var station = _context.Stations.FirstOrDefault(s => s.AdminId == adminId && s.IsActive);
            if (station == null) return View("Reviews/Reviews", new List<Review>());

            var reviews = _context.Reviews
                .Include(r => r.Customer)
                .Include(r => r.Staff)
                .Where(r => r.StationId == station.StationId)
                .OrderByDescending(r => r.CreatedAt)
                .ToList();
            return View("Reviews/Reviews", reviews);
        }

        //PROFILE
        public IActionResult Profile()
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var admin = _context.StationAdmins.Find(adminId);
            if (admin == null) return RedirectToAction("Index");
            return View("Profile/Profile", admin);
        }

        [HttpPost]
        public IActionResult Profile(string name, string? phone, string email)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var admin = _context.StationAdmins.Find(adminId);
            if (admin == null) return RedirectToAction("Index");

            if ((InputCheck.Text(name, "الاسم", 100) ?? InputCheck.Phone(phone)
                 ?? AccountUniqueness.EmailError(_context, email, "stationAdmin", admin.AdminId)) is { } inputError)
            {
                ViewBag.Error = inputError;
                return View("Profile/Profile", admin);
            }
            if (!string.IsNullOrWhiteSpace(phone) && _context.StationAdmins.Any(a => a.Phone == phone && a.AdminId != admin.AdminId))
            {
                ViewBag.Error = AccountUniqueness.PhoneTakenMessage;
                return View("Profile/Profile", admin);
            }

            admin.Name = name;
            admin.Phone = phone;
            admin.Email = email;
            _context.SaveChanges();

            HttpContext.Session.SetString("UserName", name);
            ViewBag.CurrentUserName = name;

            ViewBag.Success = "تم تحديث البيانات بنجاح";
            return View("Profile/Profile", admin);
        }

        //SUPPORT
        public IActionResult Support()
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var tickets = _context.SupportTickets
                .Where(t => t.AdminId == adminId)
                .OrderByDescending(t => t.CreatedAt)
                .ToList();
            return View("Support/Support", tickets);
        }

        [HttpGet]
        public IActionResult CreateTicket()
        {
            return View("Support/CreateTicket");
        }

        [HttpPost]
        public IActionResult CreateTicket(string title, string description)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");

            if ((InputCheck.Text(title, "العنوان", 200) ?? InputCheck.Text(description, "الوصف", 4000)) is { } inputError)
            {
                ViewBag.Error = inputError;
                return View("Support/CreateTicket");
            }

            var ticket = new SupportTicket
            {
                Title = title,
                Description = description,
                Status = "Open",
                CreatedAt = DateTime.Now,
                AdminId = adminId
            };
            _context.SupportTickets.Add(ticket);
            _context.SaveChanges();

            TempData["Success"] = "تم إرسال تذكرتك بنجاح";
            return RedirectToAction("Support");
        }

        //CONNECTOR TYPES
        public IActionResult Connectors()
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var station = _context.Stations.FirstOrDefault(s => s.AdminId == adminId && s.IsActive);

            var allConnectors = _context.ConnectorTypes.ToList();

            if (station == null)
            {
                ViewBag.SelectedIds = new List<int>();
                return View("Connectors/Connectors", allConnectors);
            }

            var selectedIds = _context.StationConnectorTypes
                .Where(sc => sc.StationId == station.StationId)
                .Select(sc => sc.ConnectorTypeId)
                .ToList();

            ViewBag.SelectedIds = selectedIds;
            return View("Connectors/Connectors", allConnectors);
        }

        [HttpPost]
        public IActionResult SaveConnectors(List<int> connectorIds)
        {
            var adminId = HttpContext.Session.GetInt32("UserId");
            var station = _context.Stations.FirstOrDefault(s => s.AdminId == adminId && s.IsActive);
            if (station == null) return RedirectToAction("Connectors");

            var existing = _context.StationConnectorTypes
                .Where(sc => sc.StationId == station.StationId)
                .ToList();
            _context.StationConnectorTypes.RemoveRange(existing);

            if (connectorIds != null)
            {
                // Only existing types, without duplicates (otherwise database constraints cause a 500)
                var validIds = _context.ConnectorTypes.Select(c => c.ConnectorTypeId).ToHashSet();
                foreach (var id in connectorIds.Distinct().Where(validIds.Contains))
                {
                    _context.StationConnectorTypes.Add(new StationConnectorType
                    {
                        StationId = station.StationId,
                        ConnectorTypeId = id
                    });
                }
            }

            _context.SaveChanges();
            TempData["Success"] = "تم حفظ أنواع الشواحن بنجاح";
            return RedirectToAction("Connectors");
        }
    }
}