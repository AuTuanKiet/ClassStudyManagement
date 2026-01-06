using ClassStudyManagement.Data;
using ClassStudyManagement.Models;
using ClassStudyManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClassStudyManagement.Controllers
{
    public class DeadlineAlertController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IAIService _aiService;

        public DeadlineAlertController(ApplicationDbContext db, IAIService aiService)
        {
            _db = db;
            _aiService = aiService;
        }

        // GET: Deadline Alerts
        public IActionResult Index()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Student")
            {
                TempData["Error"] = "Chức năng này chỉ dành cho học sinh!";
                return RedirectToAction("Index", "Home");
            }

            // Lấy cảnh báo chưa đọc
            var alerts = _db.DeadlineAlerts
                .Include(da => da.Assignment)
                    .ThenInclude(a => a.Subject)
                .Include(da => da.Assignment)
                    .ThenInclude(a => a.Class)
                .Where(da => da.UserID == userId.Value)
                .OrderByDescending(da => da.CreatedAt)
                .ToList();

            var unreadCount = alerts.Count(a => !a.IsRead);
            ViewBag.UnreadCount = unreadCount;

            return View(alerts);
        }

        // POST: Analyze and Get AI Alert
        [HttpPost]
        public async Task<IActionResult> AnalyzeDeadlines()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null || role != "Student")
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập!" });
            }

            try
            {
                var user = _db.Users.Find(userId.Value);
                
                // Lấy danh sách deadline sắp tới (7 ngày)
                var studentClassIds = _db.ClassMembers
                    .Where(cm => cm.UserID == userId.Value)
                    .Select(cm => cm.ClassID)
                    .ToList();

                var upcomingDeadlines = _db.Assignments
                    .Include(a => a.Subject)
                    .Include(a => a.Class)
                    .Include(a => a.Submissions)
                    .Where(a => studentClassIds.Contains(a.ClassID) &&
                               a.DueDate > DateTime.Now &&
                               a.DueDate <= DateTime.Now.AddDays(7))
                    .Select(a => new DeadlineInfo
                    {
                        AssignmentID = a.AssignmentID,
                        Title = a.Title,
                        Subject = a.Subject.SubjectName,
                        ClassName = a.Class.ClassName,
                        DueDate = a.DueDate,
                        MaxScore = a.MaxScore,
                        IsSubmitted = a.Submissions.Any(s => s.StudentID == userId.Value),
                        Difficulty = a.MaxScore >= 15 ? "Hard" : a.MaxScore >= 10 ? "Medium" : "Easy"
                    })
                    .OrderBy(d => d.DueDate)
                    .ToList();

                if (!upcomingDeadlines.Any())
                {
                    return Json(new
                    {
                        success = true,
                        alert = new
                        {
                            overallStatus = "Light",
                            alertMessage = "🎉 Tuyệt vời! Bạn không có deadline nào trong 7 ngày tới.",
                            prioritizedDeadlines = new List<object>(),
                            recommendations = new List<string> { "Đây là thời điểm tốt để ôn tập", "Xem trước bài mới" },
                            timeManagementAdvice = "Tận dụng thời gian này để học thêm hoặc nghỉ ngơi.",
                            needImmediateAction = false
                        }
                    });
                }

                // Tính workload
                var allSubmissions = _db.Submissions
                    .Where(s => s.StudentID == userId.Value && s.Score.HasValue)
                    .ToList();

                var workload = new StudentWorkload
                {
                    TotalPendingAssignments = _db.Assignments
                        .Count(a => studentClassIds.Contains(a.ClassID) &&
                                   !a.Submissions.Any(s => s.StudentID == userId.Value) &&
                                   a.DueDate > DateTime.Now),
                    AssignmentsDueTomorrow = upcomingDeadlines.Count(d => d.DueDate <= DateTime.Now.AddDays(1)),
                    AssignmentsDueThisWeek = upcomingDeadlines.Count,
                    AverageScore = allSubmissions.Any() ? 
                        allSubmissions.Average(s => s.Score!.Value / s.Assignment.MaxScore * 10) : 0,
                    ConsecutiveLateSubmissions = _db.Submissions
                        .Include(s => s.Assignment)
                        .Where(s => s.StudentID == userId.Value && s.SubmittedAt > s.Assignment.DueDate)
                        .OrderByDescending(s => s.SubmittedAt)
                        .Take(5)
                        .Count()
                };

                // Gọi AI
                var aiAlert = await _aiService.AnalyzeDeadlinesAsync(
                    user!.FullName,
                    upcomingDeadlines,
                    workload
                );

                // Lưu alert vào database
                foreach (var pd in aiAlert.PrioritizedDeadlines.Where(pd => pd.Priority == "Critical" || pd.Priority == "High"))
                {
                    var existingAlert = _db.DeadlineAlerts.FirstOrDefault(da =>
                        da.UserID == userId.Value &&
                        da.AssignmentID == pd.AssignmentID &&
                        da.CreatedAt >= DateTime.Now.AddHours(-24));

                    if (existingAlert == null)
                    {
                        _db.DeadlineAlerts.Add(new DeadlineAlert
                        {
                            UserID = userId.Value,
                            AssignmentID = pd.AssignmentID,
                            AlertType = pd.Priority == "Critical" ? "Urgent" : "Warning",
                            Message = $"{pd.Title}: {pd.SuggestedAction}",
                            IsRead = false,
                            CreatedAt = DateTime.Now
                        });
                    }
                }
                await _db.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    alert = aiAlert
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                });
            }
        }

        // POST: Mark as Read
        [HttpPost]
        public IActionResult MarkAsRead(int alertId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return Json(new { success = false });
            }

            var alert = _db.DeadlineAlerts.Find(alertId);
            if (alert != null && alert.UserID == userId.Value)
            {
                alert.IsRead = true;
                alert.ReadAt = DateTime.Now;
                _db.SaveChanges();
                return Json(new { success = true });
            }

            return Json(new { success = false });
        }

        // POST: Clear All Alerts
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ClearAll()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var alerts = _db.DeadlineAlerts.Where(da => da.UserID == userId.Value);
            _db.DeadlineAlerts.RemoveRange(alerts);
            _db.SaveChanges();

            TempData["Success"] = "Đã xóa tất cả cảnh báo!";
            return RedirectToAction("Index");
        }
    }
}