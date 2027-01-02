using ChargingStation.Helpers;
using ChargingStation.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChargingStation.Controllers.customer
{
    [SessionAuthorization("customer")]
    public class CustomerController : BaseController
    {
        private readonly ChargingStationContext _context;

        public CustomerController(ChargingStationContext context)
        {
            _context = context;
        }

        // DASHBOARD
        public IActionResult Index()
        {
            var customerId = HttpContext.Session.GetInt32("UserId");

            var sessions = _context.ChargingSessions
                .Where(s => s.CustomerId == customerId && s.SessionStatus == "Completed")
                .ToList();

            ViewBag.TotalSessions = sessions.Count;
            ViewBag.TotalKwh = sessions.Sum(s => s.KWhConsumed ?? 0);

            // LoyaltyProgram is per customer: a single row
            var loyalty = _context.LoyaltyPrograms
                .FirstOrDefault(l => l.CustomerId == customerId);

            int totalPoints = loyalty?.TotalPoints ?? 0;
            ViewBag.TotalPoints = totalPoints;
            // The tier is based on lifetime points, not the current balance
            int lifetimePoints = loyalty?.LifetimePoints ?? 0;
            ViewBag.LifetimePoints = lifetimePoints;

            var allTiers = _context.TierConfigs
                .OrderBy(t => t.MinPoints)
                .ToList();

            var currentTierCfg = allTiers.LastOrDefault(t => t.MinPoints <= lifetimePoints);
            var nextTierCfg = allTiers.FirstOrDefault(t => t.MinPoints > lifetimePoints);

            ViewBag.CurrentTier = currentTierCfg?.TierName ?? "Bronze";
            ViewBag.NextTier = nextTierCfg?.TierName;
            ViewBag.NextTierPoints = nextTierCfg?.MinPoints;
            ViewBag.CurrentTierMin = currentTierCfg?.MinPoints ?? 0;
            // Are other tiers defined at all? (to tell "top tier reached" apart from "no other tiers defined")
            ViewBag.HasMoreTiers = allTiers.Count > 1;
            // Index of the current tier (0 = first), used to pick its color and icon
            var currentTierIndex = currentTierCfg != null ? allTiers.IndexOf(currentTierCfg) : 0;
            ViewBag.CurrentTierIndex = currentTierIndex < 0 ? 0 : currentTierIndex;

            if (nextTierCfg != null)
            {
                var range = nextTierCfg.MinPoints - (currentTierCfg?.MinPoints ?? 0);
                var progress = range > 0
                    ? (int)(((double)(lifetimePoints - (currentTierCfg?.MinPoints ?? 0)) / range) * 100)
                    : 100;
                ViewBag.TierProgress = Math.Min(progress, 100);
                ViewBag.PointsToNext = nextTierCfg.MinPoints - lifetimePoints;
            }
            else
            {
                ViewBag.TierProgress = 100;
                ViewBag.PointsToNext = 0;
            }

            var recentSessions = _context.ChargingSessions
                .Include(s => s.Station)
                .Where(s => s.CustomerId == customerId && s.SessionStatus == "Completed")
                .OrderByDescending(s => s.StartTime)
                .Take(3)
                .ToList();

            ViewBag.RecentSessions = recentSessions;

            // If the customer's car is charging now, it's the first thing on the page
            ViewBag.ActiveSession = _context.ChargingSessions
                .Include(s => s.Station)
                .Include(s => s.Customer)
                .FirstOrDefault(s => s.CustomerId == customerId && s.SessionStatus == "InProgress");

            return View("Dashboard/Index");
        }

        // STATIONS
        public IActionResult Stations()
        {
            var stations = _context.Stations
                .Where(s => s.IsActive)
                .Include(s => s.StationConnectorTypes)
                    .ThenInclude(sc => sc.ConnectorType)
                .ToList();
            return View("Stations/Stations", stations);
        }

        // CHARGING HISTORY
        public IActionResult History()
        {
            var customerId = HttpContext.Session.GetInt32("UserId");

            var sessions = _context.ChargingSessions
                .Include(s => s.Station)
                .Where(s => s.CustomerId == customerId && s.SessionStatus == "Completed")
                .OrderByDescending(s => s.StartTime)
                .ToList();

            var reviewedSessionIds = _context.Reviews
                .Where(r => r.CustomerId == customerId && r.SessionId != null)
                .Select(r => r.SessionId!.Value)
                .ToList();
            ViewBag.ReviewedSessionIds = reviewedSessionIds;

            return View("History/History", sessions);
        }

        // WALLET
        public IActionResult Wallet()
        {
            var customerId = HttpContext.Session.GetInt32("UserId");

            // LoyaltyProgram is per customer: a single row
            var loyalty = _context.LoyaltyPrograms
                .FirstOrDefault(l => l.CustomerId == customerId);

            int totalPoints = loyalty?.TotalPoints ?? 0;
            ViewBag.TotalPoints = totalPoints;
            // The tier is based on lifetime points, not the current balance
            int lifetimePoints = loyalty?.LifetimePoints ?? 0;
            ViewBag.LifetimePoints = lifetimePoints;

            var allTiers = _context.TierConfigs
                .OrderBy(t => t.MinPoints)
                .ToList();
            ViewBag.AllTiers = allTiers;

            var currentTierCfg = allTiers.LastOrDefault(t => t.MinPoints <= lifetimePoints);
            var nextTierCfg = allTiers.FirstOrDefault(t => t.MinPoints > lifetimePoints);
            ViewBag.CurrentTier = currentTierCfg?.TierName ?? "Bronze";
            ViewBag.NextTier = nextTierCfg?.TierName;
            ViewBag.NextTierPoints = nextTierCfg?.MinPoints;
            ViewBag.CurrentTierMin = currentTierCfg?.MinPoints ?? 0;
            ViewBag.HasMoreTiers = allTiers.Count > 1;
            var currentTierIndex = currentTierCfg != null ? allTiers.IndexOf(currentTierCfg) : 0;
            ViewBag.CurrentTierIndex = currentTierIndex < 0 ? 0 : currentTierIndex;

            if (nextTierCfg != null)
            {
                var range = nextTierCfg.MinPoints - (currentTierCfg?.MinPoints ?? 0);
                var progress = range > 0
                    ? (int)(((double)(lifetimePoints - (currentTierCfg?.MinPoints ?? 0)) / range) * 100)
                    : 100;
                ViewBag.TierProgress = Math.Min(progress, 100);
                ViewBag.PointsToNext = nextTierCfg.MinPoints - lifetimePoints;
            }
            else
            {
                ViewBag.TierProgress = 100;
                ViewBag.PointsToNext = 0;
            }

            var today = DateTime.Today;
            var rewards = _context.RewardPartners
                .Where(r => (r.StartDate == null || r.StartDate <= today)
                         && (r.ExpiredDate == null || r.ExpiredDate >= today))
                .ToList();
            ViewBag.Rewards = rewards;

            var coupons = _context.CustomerCoupons
                .Include(c => c.Reward)
                .Where(c => c.CustomerId == customerId && c.Status == "Valid")
                .OrderByDescending(c => c.RedeemedDate)
                .ToList();
            ViewBag.Coupons = coupons;

            return View("Wallet/Wallet");
        }

        // REDEEM REWARD
        [HttpPost]
        public IActionResult RedeemReward(int rewardId)
        {
            var customerId = HttpContext.Session.GetInt32("UserId");

            var reward = _context.RewardPartners.Find(rewardId);
            if (reward == null) return RedirectToAction("Wallet");

            // Same rule as the wallet page: the reward must have started and not expired
            var today = DateTime.Today;
            if ((reward.StartDate != null && reward.StartDate > today)
                || (reward.ExpiredDate != null && reward.ExpiredDate < today))
            {
                TempData["RedeemError"] = "هذا العرض غير متاح حالياً";
                return RedirectToAction("Wallet");
            }

            int cost = reward.PointsRequired;
            // Extra guard: a zero or negative cost would increase the balance instead of reducing it
            if (cost <= 0) return RedirectToAction("Wallet");
            using var tx = _context.Database.BeginTransaction();

            // Check and deduct in a single UPDATE: if two requests arrive at once,
            // the second finds an insufficient balance and does nothing (no double redemption)
            // The tier uses LifetimePoints, so redeeming doesn't lower it
            int updated = _context.LoyaltyPrograms
                .Where(l => l.CustomerId == customerId && l.TotalPoints >= cost)
                .ExecuteUpdate(s => s.SetProperty(l => l.TotalPoints, l => l.TotalPoints - cost));

            if (updated == 0)
            {
                TempData["RedeemError"] = "نقاطك غير كافية لاستبدال هذا العرض";
                return RedirectToAction("Wallet");
            }

            _context.CustomerCoupons.Add(new CustomerCoupon
            {
                CustomerId = customerId,
                RewardId = rewardId,
                Status = "Valid",
                RedeemedDate = DateTime.Now
            });
            _context.SaveChanges();
            tx.Commit();

            TempData["RedeemSuccess"] = $"تم استبدال العرض بنجاح! كود التحقق: {reward.PartnerCode}";
            return RedirectToAction("Wallet");
        }

        // PROFILE
        public IActionResult Profile()
        {
            var customerId = HttpContext.Session.GetInt32("UserId");
            var customer = _context.Customers.Find(customerId);
            if (customer == null) return RedirectToAction("Index");
            return View("Profile/Profile", customer);
        }

        [HttpPost]
        public IActionResult Profile(string name, string? phone, string? email)
        {
            var customerId = HttpContext.Session.GetInt32("UserId");
            var customer = _context.Customers.Find(customerId);
            if (customer == null) return RedirectToAction("Index");

            if ((InputCheck.Text(name, "الاسم", 100) ?? InputCheck.Phone(phone)
                 ?? AccountUniqueness.EmailError(_context, email, "customer", customer.CustomerId)) is { } inputError)
            {
                ViewBag.Error = inputError;
                return View("Profile/Profile", customer);
            }
            if (!string.IsNullOrWhiteSpace(phone) && _context.Customers.Any(c => c.Phone == phone && c.CustomerId != customer.CustomerId))
            {
                ViewBag.Error = AccountUniqueness.PhoneTakenMessage;
                return View("Profile/Profile", customer);
            }

            customer.Name = name;
            customer.Phone = phone;
            customer.Email = email;
            _context.SaveChanges();

            HttpContext.Session.SetString("UserName", name);
            ViewBag.CurrentUserName = name;
            ViewBag.Success = "تم تحديث البيانات بنجاح";
            return View("Profile/Profile", customer);
        }

        //REVIEWS
        [HttpGet]
        public IActionResult AddReview(int sessionId)
        {
            var customerId = HttpContext.Session.GetInt32("UserId");
            var session = _context.ChargingSessions
                .Include(s => s.Station)
                .Include(s => s.Staff)
                .FirstOrDefault(s => s.SessionId == sessionId && s.CustomerId == customerId && s.SessionStatus == "Completed");

            if (session == null) return RedirectToAction("History");

            if (_context.Reviews.Any(r => r.SessionId == sessionId))
            {
                TempData["Info"] = "تم تقييم هذه الجلسة مسبقاً";
                return RedirectToAction("History");
            }

            return View("Reviews/AddReview", session);
        }

        [HttpPost]
        public IActionResult AddReview(int sessionId, int rating, string? comment)
        {
            var customerId = HttpContext.Session.GetInt32("UserId");
            var session = _context.ChargingSessions
                .Include(s => s.Station)
                .Include(s => s.Staff)
                .FirstOrDefault(s => s.SessionId == sessionId && s.CustomerId == customerId && s.SessionStatus == "Completed");

            if (session == null) return RedirectToAction("History");

            if (_context.Reviews.Any(r => r.SessionId == sessionId))
                return RedirectToAction("History");

            if (rating < 1 || rating > 5 || InputCheck.Text(comment, "التعليق", 500, required: false) != null)
            {
                ViewBag.Error = rating < 1 || rating > 5 ? "يرجى اختيار تقييم بين 1 و 5" : "التعليق لازم يكون 500 حرف أو أقل";
                return View("Reviews/AddReview", session);
            }

            var review = new Review
            {
                Rating = rating,
                Comment = comment,
                CreatedAt = DateTime.Now,
                CustomerId = customerId,
                StaffId = session.StaffId,
                StationId = session.StationId,
                SessionId = sessionId
            };
            _context.Reviews.Add(review);
            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateException)
            {
                // Double submit: the first review was saved and the database rejected the second (one review per session)
                return RedirectToAction("History");
            }

            TempData["Success"] = "شكراً لتقييمك!";
            return RedirectToAction("History");
        }

        //SUPPORT
        public IActionResult Support()
        {
            var customerId = HttpContext.Session.GetInt32("UserId");
            var tickets = _context.SupportTickets
                .Where(t => t.CustomerId == customerId)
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
            var customerId = HttpContext.Session.GetInt32("UserId");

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
                CustomerId = customerId
            };
            _context.SupportTickets.Add(ticket);
            _context.SaveChanges();

            TempData["Success"] = "تم إرسال طلبك بنجاح، سيتم التواصل معك عبر هاتفك قريباً";
            return RedirectToAction("Support");
        }
    }
}