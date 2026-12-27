using System.Diagnostics;
using ChargingStation.Models;
using Microsoft.AspNetCore.Mvc;

namespace ChargingStation.Controllers
{
    // Generic error page that UseExceptionHandler("/Home/Error") redirects to in production
    public class HomeController : Controller
    {
        [IgnoreAntiforgeryToken]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
