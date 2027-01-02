using ChargingStation.Helpers;
using ChargingStation.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChargingStation.Controllers
{
    [SessionAuthorization("owner")]
    public class OwnerController : BaseController
    {
        private readonly ChargingStationContext _context;

        public OwnerController(ChargingStationContext context)
        {
            _context = context;
        }

        //DASHBOARD
        public IActionResult Index()
        {
            ViewBag.TotalStations = _context.Stations.Count(s => s.IsActive);
            ViewBag.TotalAdmins = _context.StationAdmins.Count(a => a.IsActive);
            ViewBag.TotalSessions = _context.ChargingSessions.Count();
            ViewBag.TotalRevenue = _context.ChargingSessions
                .Where(s => s.SessionStatus == "Completed")
                .Sum(s => s.TotalPrice);

            ViewBag.TopStations = _context.Stations
                .Where(s => s.IsActive)
                .Select(s => new
                {
                    s.StationName,
                    SessionCount = s.ChargingSessions.Count()
                })
                .OrderByDescending(s => s.SessionCount)
                .Take(5)
                .ToList();

            ViewBag.Daily = DailyTotals.Last(_context.ChargingSessions, DateTime.Today);

            // Every active station on the network map, sized by its sessions
            ViewBag.Network = _context.Stations
                .Where(s => s.IsActive)
                .Select(s => new { s.StationName, s.LocationCoordinates, SessionCount = s.ChargingSessions.Count() })
                .ToList()
                .Select(s => new { name = s.StationName, c = Geo.Coords(s.LocationCoordinates), count = s.SessionCount })
                .Where(s => s.c.Lat != 0)
                .Select(s => new { s.name, lat = s.c.Lat, lng = s.c.Lng, s.count })
                .ToList();

            return View("Dashboard/Index");
        }

        //ADMINS
        public IActionResult Admins()
        {
            var admins = _context.StationAdmins
                .Where(a => a.IsActive)
                .Include(a => a.Stations.Where(s => s.IsActive))
                .ToList();
            ViewBag.InactiveAdmins = _context.StationAdmins
                .Where(a => !a.IsActive)
                .AsEnumerable()
                .Select(a => (a.AdminId, a.Name, (string?)a.Email))
                .ToList();
            return View("Admins/Admins", admins);
        }

        // Reactivates a disabled admin; the subscription is reactivated too since disabling paused it
        [HttpPost]
        public IActionResult ReactivateAdmin(int id)
        {
            var admin = _context.StationAdmins.FirstOrDefault(a => a.AdminId == id && !a.IsActive);
            if (admin == null) return NotFound();
            admin.IsActive = true;
            admin.SubscriptionStatus = "Active";
            _context.SaveChanges();
            return RedirectToAction("Admins");
        }

        public IActionResult AddAdmin()
        {
            ViewBag.Stations = _context.Stations.Where(s => s.IsActive).ToList();
            return View("Admins/AddAdmin");
        }

        [HttpPost]
        public IActionResult AddAdmin(ChargingStation.Models.StationAdmin admin)
        {
            if ((InputCheck.Text(admin.Name, "الاسم", 100) ?? InputCheck.Phone(admin.Phone)
                 ?? AccountUniqueness.EmailError(_context, admin.Email)) is { } inputError)
            {
                ViewBag.Error = inputError;
                ViewBag.Stations = _context.Stations.Where(s => s.IsActive).ToList();
                return View("Admins/AddAdmin", admin);
            }
            if (!string.IsNullOrWhiteSpace(admin.Phone) && _context.StationAdmins.Any(a => a.Phone == admin.Phone))
            {
                ViewBag.Error = AccountUniqueness.PhoneTakenMessage;
                ViewBag.Stations = _context.Stations.Where(s => s.IsActive).ToList();
                return View("Admins/AddAdmin", admin);
            }

            // Random temporary password shown to the owner once; the admin must change it on first sign-in
            var tempPassword = PasswordPolicy.GenerateTemporary();
            admin.AdminId = 0; // The database assigns the id, not the form
            admin.Password = BCrypt.Net.BCrypt.HashPassword(tempPassword);
            admin.MustChangePassword = true;
            admin.SubscriptionStatus = "Active";
            admin.IsActive = true; // Must be explicit: otherwise EF saves false and the admin is created disabled
            _context.StationAdmins.Add(admin);
            _context.SaveChanges();

            TempData["NewAccountName"] = admin.Name;
            TempData["NewAccountEmail"] = admin.Email;
            TempData["NewAccountPassword"] = tempPassword;
            return RedirectToAction("Admins");
        }

        public IActionResult EditAdmin(int id)
        {
            var admin = _context.StationAdmins.Find(id);
            if (admin == null) return NotFound();
            ViewBag.Stations = _context.Stations.Where(s => s.IsActive).ToList();
            return View("Admins/EditAdmin", admin);
        }

        [HttpPost]
        public IActionResult EditAdmin(ChargingStation.Models.StationAdmin admin)
        {
            var existing = _context.StationAdmins.Find(admin.AdminId);
            if (existing == null) return NotFound();

            string? error = InputCheck.Text(admin.Name, "الاسم", 100) ?? InputCheck.Phone(admin.Phone);
            if (error != null) { }
            else if (AccountUniqueness.EmailError(_context, admin.Email, "stationAdmin", existing.AdminId) is { } emailError)
                error = emailError;
            else if (!string.IsNullOrWhiteSpace(admin.Phone) && _context.StationAdmins.Any(a => a.Phone == admin.Phone && a.AdminId != existing.AdminId))
                error = AccountUniqueness.PhoneTakenMessage;
            if (error != null)
            {
                ViewBag.Error = error;
                ViewBag.Stations = _context.Stations.Where(s => s.IsActive).ToList();
                return View("Admins/EditAdmin", existing);
            }

            existing.Name = admin.Name;
            existing.Email = admin.Email;
            existing.Phone = admin.Phone;
            // Same values the database CHECK allows; anything else would cause a 500
            if (admin.SubscriptionStatus == "Active" || admin.SubscriptionStatus == "Inactive")
                existing.SubscriptionStatus = admin.SubscriptionStatus;


            _context.SaveChanges();
            return RedirectToAction("Admins");
        }

        [HttpPost]
        public IActionResult DeleteAdmin(int id)
        {
            var admin = _context.StationAdmins.Find(id);
            if (admin == null) return NotFound();
            if (HasOpenSessions(id))
            {
                TempData["Error"] = OpenSessionsMessage;
                return RedirectToAction("Admins");
            }
            // Disable instead of delete: history is kept, and the admin and their staff can't sign in
            admin.IsActive = false;
            admin.SubscriptionStatus = "Inactive";
            _context.SaveChanges();
            return RedirectToAction("Admins");
        }

        // Disabling or pausing an admin signs out their staff, so nobody could close open sessions at their stations,
        // and the car would be stuck (it can't charge anywhere else). Those sessions must finish first
        private bool HasOpenSessions(int adminId) =>
            _context.ChargingSessions.Any(s => s.Station!.AdminId == adminId && s.SessionStatus == "InProgress");
        private const string OpenSessionsMessage = "في جلسات شحن جارية بمحطات هالمدير، لازم تخلص قبل التعطيل أو إيقاف الاشتراك";

        //STATIONS
        public IActionResult Stations()
        {
            var stations = _context.Stations
                .Where(s => s.IsActive)
                .Include(s => s.Admin)
                .ToList();
            ViewBag.InactiveStations = _context.Stations
                .Where(s => !s.IsActive)
                .AsEnumerable()
                .Select(s => (s.StationId, s.StationName, s.LocationCoordinates))
                .ToList();
            return View("Stations/Stations", stations);
        }

        // Brings a disabled station back into the lists
        [HttpPost]
        public IActionResult ReactivateStation(int id)
        {
            var station = _context.Stations.FirstOrDefault(s => s.StationId == id && !s.IsActive);
            if (station == null) return NotFound();
            station.IsActive = true;
            _context.SaveChanges();
            return RedirectToAction("Stations");
        }

        public IActionResult AddStation()
        {
            ViewBag.Admins = _context.StationAdmins
                .Where(a => a.SubscriptionStatus == "Active" && a.IsActive)
                .ToList();
            return View("Stations/AddStation");
        }

        [HttpPost]
        public IActionResult AddStation(Station station)
        {
            if (StationError(station) is { } error)
            {
                ViewBag.Error = error;
                ViewBag.KWhPrice = station.KWhPrice;
                ViewBag.Admins = _context.StationAdmins.Where(a => a.SubscriptionStatus == "Active" && a.IsActive).ToList();
                return View("Stations/AddStation");
            }

            station.StationId = 0; // The database assigns the id, not the form
            station.IsActive = true; // Must be explicit: otherwise EF saves false and the station is created disabled
            _context.Stations.Add(station);
            _context.SaveChanges();
            return RedirectToAction("Stations");
        }

        // Station validation: name and location fit their columns, the default price is above zero
        // (it applies whenever no special pricing exists), and the admin must exist and be active
        private string? StationError(Station s) =>
            InputCheck.Text(s.StationName, "اسم المحطة", 100)
            ?? InputCheck.Text(s.LocationCoordinates, "الموقع", 100, required: false)
            ?? InputCheck.Range(s.KWhPrice, "السعر الافتراضي", 0.01m, 100m)
            ?? (s.AdminId != null && !_context.StationAdmins.Any(a => a.AdminId == s.AdminId && a.IsActive)
                ? "المدير المختار غير موجود أو معطّل" : null);

        public IActionResult EditStation(int id)
        {
            var station = _context.Stations.Find(id);
            if (station == null) return NotFound();
            ViewBag.Admins = _context.StationAdmins
                .Where(a => a.SubscriptionStatus == "Active" && a.IsActive)
                .ToList();
            return View("Stations/EditStation", station);
        }

        [HttpPost]
        public IActionResult EditStation(Station station)
        {
            var existing = _context.Stations.Find(station.StationId);
            if (existing == null) return NotFound();

            if (StationError(station) is { } error)
            {
                ViewBag.Error = error;
                ViewBag.Admins = _context.StationAdmins.Where(a => a.SubscriptionStatus == "Active" && a.IsActive).ToList();
                return View("Stations/EditStation", station);
            }

            // Changing the station's admin moves its staff to the new admin;
            // otherwise the old admin keeps control and the new one can't see them
            if (existing.AdminId != station.AdminId)
                _context.Staff.Where(s => s.StationId == existing.StationId)
                    .ExecuteUpdate(s => s.SetProperty(x => x.AdminId, station.AdminId));

            existing.StationName = station.StationName;
            existing.LocationCoordinates = station.LocationCoordinates;
            existing.KWhPrice = station.KWhPrice;
            existing.AdminId = station.AdminId;

            _context.SaveChanges();
            return RedirectToAction("Stations");
        }

        [HttpPost]
        public IActionResult DeleteStation(int id)
        {
            var station = _context.Stations.Find(id);
            if (station == null) return NotFound();
            if (_context.ChargingSessions.Any(s => s.StationId == id && s.SessionStatus == "InProgress"))
            {
                TempData["Error"] = "في جلسات شحن جارية بهاي المحطة، لازم تخلص قبل التعطيل";
                return RedirectToAction("Stations");
            }
            // Disable instead of delete: past sessions and reports are kept, the station leaves the lists
            station.IsActive = false;
            _context.SaveChanges();
            return RedirectToAction("Stations");
        }

        [HttpPost]
        public IActionResult ToggleSubscription(int id)
        {
            var admin = _context.StationAdmins.Find(id);
            if (admin == null) return NotFound();
            if (admin.SubscriptionStatus == "Active" && HasOpenSessions(id))
            {
                TempData["Error"] = OpenSessionsMessage;
                return RedirectToAction("Stations");
            }

            admin.SubscriptionStatus = admin.SubscriptionStatus == "Active" ? "Inactive" : "Active";
            _context.SaveChanges();
            return RedirectToAction("Stations");
        }

        //TIERS
        public IActionResult Tiers()
        {
            var tiers = _context.TierConfigs
                .OrderBy(t => t.MinPoints)
                .ToList();

            var distribution = _context.LoyaltyPrograms
                .GroupBy(l => l.CurrentTier)
                .ToDictionary(g => g.Key ?? "Bronze", g => g.Count());

            ViewBag.TierDistribution = distribution;
            return View("Tiers/Tiers", tiers);
        }

        [HttpPost]
        public IActionResult SaveTiers(List<TierConfig> tiers)
        {
            // Validate before deleting: on error the existing tiers stay untouched
            string? error = null;
            if (tiers == null || tiers.Count == 0)
                error = "لازم يكون في مستوى واحد على الأقل";
            else if (tiers.Select(t => InputCheck.Text(t.TierName, "اسم المستوى", 20)).FirstOrDefault(e => e != null) is { } nameError)
                error = nameError;
            else if (tiers.Select(t => t.TierName.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != tiers.Count)
                error = "أسماء المستويات لازم تكون مختلفة";
            else if (tiers.Any(t => t.MinPoints < 0 || t.MinPoints > 10_000_000 || t.BonusPoints < 0 || t.BonusPoints > 10_000))
                error = "النقاط لازم تكون أرقام موجبة (الحد الأدنى للمستوى من 0، والبونص من 0 لـ 10000)";
            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction("Tiers");
            }

            var existing = _context.TierConfigs.ToList();
            _context.TierConfigs.RemoveRange(existing);

            foreach (var tier in tiers!)
            {
                tier.TierId = 0; // The database assigns the id, not the form
                tier.TierName = tier.TierName.Trim();
                if (tier.TierName == "Bronze") tier.MinPoints = 0;
                _context.TierConfigs.Add(tier);
            }
            _context.SaveChanges();

            // Recalculate every customer's CurrentTier from LifetimePoints
            var loyalties = _context.LoyaltyPrograms.ToList();
            var newTiers = _context.TierConfigs
                .OrderByDescending(t => t.MinPoints)
                .ToList();

            foreach (var loyalty in loyalties)
            {
                var correctTier = newTiers
                    .FirstOrDefault(t => t.MinPoints <= (loyalty.LifetimePoints ?? 0));
                loyalty.CurrentTier = correctTier?.TierName ?? "Bronze";
            }
            _context.SaveChanges();

            TempData["Success"] = "تم حفظ إعدادات المستويات بنجاح";
            return RedirectToAction("Tiers");
        }

        //PARTNERS
        public IActionResult Partners()
        {
            var partners = _context.RewardPartners.ToList();
            return View("Partners/Partners", partners);
        }

        [HttpGet]
        public IActionResult AddPartner()
        {
            return View("Partners/AddPartner");
        }

        [HttpPost]
        public IActionResult AddPartner(RewardPartner partner)
        {
            // Points required must be positive: a negative cost would increase the balance on redemption
            if ((InputCheck.Text(partner.PartnerName, "اسم الشريك", 100)
                 ?? InputCheck.Text(partner.RewardDescription, "وصف العرض", 1000, required: false)
                 ?? InputCheck.Range(partner.PointsRequired, "النقاط المطلوبة", 1, 1_000_000)) is { } inputError)
            {
                ViewBag.Error = inputError;
                return View("Partners/AddPartner", partner);
            }
            if (partner.StartDate.HasValue && partner.StartDate.Value.Date < DateTime.Today)
            {
                ViewBag.Error = "تاريخ البداية لا يمكن أن يكون في الماضي";
                return View("Partners/AddPartner", partner);
            }
            if (partner.StartDate.HasValue && partner.ExpiredDate.HasValue && partner.ExpiredDate.Value.Date < partner.StartDate.Value.Date)
            {
                ViewBag.Error = "تاريخ الانتهاء لازم يكون بعد تاريخ البداية";
                return View("Partners/AddPartner", partner);
            }
            if (!partner.StartDate.HasValue && partner.ExpiredDate.HasValue && partner.ExpiredDate.Value.Date < DateTime.Today)
            {
                ViewBag.Error = "تاريخ الانتهاء لا يمكن أن يكون في الماضي";
                return View("Partners/AddPartner", partner);
            }
            partner.RewardId = 0; // The database assigns the id, not the form
            partner.PartnerCode = GeneratePartnerCode();
            _context.RewardPartners.Add(partner);
            _context.SaveChanges();
            return RedirectToAction("Partners");
        }

        [HttpPost]
        public IActionResult DeletePartner(int id)
        {
            var partner = _context.RewardPartners.Find(id);
            if (partner == null) return NotFound();
            if (_context.CustomerCoupons.Any(c => c.RewardId == id))
            {
                TempData["Error"] = "ما بتقدر تحذف شريك عنده كوبونات مستبدلة. لإيقافه خلّي تاريخ انتهائه اليوم";
                return RedirectToAction("Partners");
            }
            _context.RewardPartners.Remove(partner);
            _context.SaveChanges();
            return RedirectToAction("Partners");
        }

        private string GeneratePartnerCode()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            // Cryptographically secure (not Random) so the code can't be guessed
            return new string(Enumerable.Range(0, 8)
                .Select(_ => chars[System.Security.Cryptography.RandomNumberGenerator.GetInt32(chars.Length)]).ToArray());
        }

        //SETTINGS
        public IActionResult Settings()
        {
            var settings = _context.SystemSettings.FirstOrDefault();
            if (settings == null)
            {
                settings = new SystemSetting { PointsPerDinar = 0 };
                _context.SystemSettings.Add(settings);
                _context.SaveChanges();
            }
            return View("Settings/Settings", settings);
        }

        [HttpPost]
        public IActionResult Settings(int pointsPerDinar)
        {
            // Negative gives negative points; too large overflows the points calculation
            if (InputCheck.Range(pointsPerDinar, "النقاط لكل دينار", 0, 1000) is { } rangeError)
            {
                TempData["Error"] = rangeError;
                return RedirectToAction("Settings");
            }

            var settings = _context.SystemSettings.FirstOrDefault();
            if (settings == null)
            {
                settings = new SystemSetting { PointsPerDinar = pointsPerDinar };
                _context.SystemSettings.Add(settings);
            }
            else
            {
                settings.PointsPerDinar = pointsPerDinar;
            }
            _context.SaveChanges();

            TempData["Success"] = "تم حفظ إعدادات النقاط بنجاح";
            return RedirectToAction("Settings");
        }
        //SUPPORT
        public IActionResult Support()
        {
            var tickets = _context.SupportTickets
                .Include(t => t.Admin)
                .Include(t => t.Customer)
                .OrderByDescending(t => t.CreatedAt)
                .ToList();
            return View("Support/Support", tickets);
        }

        [HttpPost]
        public IActionResult UpdateTicketStatus(int id, string status)
        {
            // Same values the database CHECK allows; anything else would cause a 500
            if (status != "Open" && status != "InProgress" && status != "Closed")
                return BadRequest();

            var ticket = _context.SupportTickets.Find(id);
            if (ticket == null) return NotFound();

            ticket.Status = status;
            if (status == "Closed")
                ticket.ResolvedAt = DateTime.Now;

            _context.SaveChanges();
            return RedirectToAction("Support");
        }

         //CONNECTOR TYPES
        public IActionResult Connectors()
        {
            var connectors = _context.ConnectorTypes.ToList();
            return View("Connectors/Connectors", connectors);
        }

        [HttpGet]
        public IActionResult AddConnector()
        {
            return View("Connectors/AddConnector");
        }

        [HttpPost]
        public IActionResult AddConnector(ConnectorType connector)
        {
            if ((InputCheck.Text(connector.Name, "اسم الشاحن", 100) ?? InputCheck.Text(connector.Code, "الكود", 30)) is { } inputError)
            {
                ViewBag.Error = inputError;
                return View("Connectors/AddConnector", connector);
            }
            connector.ConnectorTypeId = 0; // The database assigns the id, not the form
            if (_context.ConnectorTypes.Any(c => c.Code == connector.Code))
            {
                ViewBag.Error = "هذا الكود مستخدم مسبقاً";
                return View("Connectors/AddConnector", connector);
            }

            _context.ConnectorTypes.Add(connector);
            _context.SaveChanges();

            TempData["Success"] = "تم إضافة نوع الشاحن بنجاح";
            return RedirectToAction("Connectors");
        }

        [HttpPost]
        public IActionResult DeleteConnector(int id)
        {
            var connector = _context.ConnectorTypes.Find(id);
            if (connector == null) return NotFound();
            if (_context.StationConnectorTypes.Any(sc => sc.ConnectorTypeId == id))
            {
                TempData["Error"] = "نوع الشاحن هذا مستخدم بمحطات، لازم يتشال منها أول";
                return RedirectToAction("Connectors");
            }

            _context.ConnectorTypes.Remove(connector);
            _context.SaveChanges();
            return RedirectToAction("Connectors");
        }

    }
}