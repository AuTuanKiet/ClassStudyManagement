using System.Diagnostics;
using ClassStudyManagement.Models;
using ClassStudyManagement.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClassStudyManagement.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _db;

        public HomeController(ApplicationDbContext db)
        {
            _db = db;
        }

        public IActionResult Index()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = _db.Users.FirstOrDefault(x => x.ID == userId);

            var classes = _db.Classes
                .Where(c => c.TeacherID == userId || _db.ClassMembers.Any(m => m.UserID == userId && m.ClassID == c.ID))
                .ToList();

            ViewBag.User = user;

            // Kiểm tra xem bảng Submissions có tồn tại không
            try
            {
                // Teacher view
                ViewBag.OpenAssignments = _db.Assignments.Count();
                ViewBag.UnmarkedSubmissions = _db.Submissions.Count(s => s.Score == null);

                // Student view
                ViewBag.CompletedAssignments = _db.Submissions.Count(s => s.StudentID == userId && s.Status == "Submitted");
                ViewBag.PendingAssignments = _db.Assignments.Count(a => !a.Submissions.Any(s => s.StudentID == userId && s.Status == "Submitted"));
            }
            catch (Exception)
            {
                // Nếu bảng Submissions chưa tồn tại hoặc thiếu cột, gán giá trị mặc định
                ViewBag.OpenAssignments = 0;
                ViewBag.UnmarkedSubmissions = 0;
                ViewBag.CompletedAssignments = 0;
                ViewBag.PendingAssignments = 0;
            }

            return View(classes);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
