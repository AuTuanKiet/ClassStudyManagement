using ClassStudyManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClassStudyManagement.Controllers
{
    public class AdminController : Controller
    {
        // GET: AI Statistics
        [HttpGet]
        public IActionResult AIStatistics()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null || role != "Admin")
            {
                TempData["Error"] = "Chỉ admin mới có quyền xem thống kê!";
                return RedirectToAction("Index", "Home");
            }

            var (currentCount, maxCount, lastReset) = MonitoredAIService.GetStatistics();

            ViewBag.CurrentCount = currentCount;
            ViewBag.MaxCount = maxCount;
            ViewBag.LastReset = lastReset;
            ViewBag.TimeUntilReset = lastReset.AddHours(1) - DateTime.UtcNow;

            return View();
        }

        // POST: Reset AI Counter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ResetAICounter()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null || role != "Admin")
            {
                TempData["Error"] = "Chỉ admin mới có quyền reset counter!";
                return RedirectToAction("Index", "Home");
            }

            MonitoredAIService.ResetCounter();
            TempData["Success"] = "Đã reset AI request counter thành công!";

            return RedirectToAction("AIStatistics");
        }
    }
}