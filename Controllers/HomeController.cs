using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RepairTracker.DBModels;
using RepairTracker.Models;
using System.Diagnostics;

namespace RepairTracker.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly GameRepairContext _context;

        public HomeController(GameRepairContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public IActionResult Index()
        {
            // Get the user name from the session
            var userName = HttpContext.Session.GetString("UserName");

            // Get the unique session ID
            string sessionId = HttpContext.Session.Id;

            ViewBag.UserName = userName;
            ViewBag.SessionId = sessionId;

            // Use the session ID for logging or debugging
            Console.WriteLine($"Session ID: {sessionId}");

            userName = "DavidShoe";
            var techId = _context.AspNetUsers
                .Where(u => u.UserName == userName)
                .Select(u => u.Id)
                .FirstOrDefault();

            if (techId == null)
            {
                _logger.LogError($"User '{userName}' not found.");
                return View("Error", new ErrorViewModel { RequestId = "User not found" });
            }

            var repairs = _context.Repairs.ToList();

            var activeRepairs = _context.Repairs
                .Where(r => r.UserId == techId && r.FinishedDate == null && r.StartDate != null)
                .Include(r => r.Game)
                .ToList();

            ViewBag.ActiveRepairs = activeRepairs;

            return View(activeRepairs);
        }

        [AllowAnonymous]
        public IActionResult Privacy()
        {
            return Redirect("/privacy");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
