using ClassStudyManagement.Data;
using ClassStudyManagement.Models;
using ClassStudyManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ClassStudyManagement.Controllers
{
    public class LearningPathController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IAIService _aiService;

        public LearningPathController(ApplicationDbContext db, IAIService aiService)
        {
            _db = db;
            _aiService = aiService;
        }

        // GET: Learning Path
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

            // Lấy danh sách môn học của student
            var studentClassIds = _db.ClassMembers
                .Where(cm => cm.UserID == userId.Value)
                .Select(cm => cm.ClassID)
                .ToList();

            var classSubjectIds = _db.ClassSubjects
                .Where(cs => studentClassIds.Contains(cs.ClassID))
                .Select(cs => cs.SubjectID)
                .Distinct()
                .ToList();

            var subjects = _db.Subjects
                .Where(s => classSubjectIds.Contains(s.SubjectID))
                .ToList();

            ViewBag.Subjects = new SelectList(subjects, "SubjectID", "SubjectName");

            return View();
        }

        // POST: Generate Learning Path
        [HttpPost]
        public async Task<IActionResult> GeneratePath(int subjectId, string goal, int durationWeeks)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null || role != "Student")
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập với tài khoản học sinh!" });
            }

            try
            {
                var user = _db.Users.Find(userId.Value);
                var subject = _db.Subjects.Find(subjectId);

                if (user == null || subject == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy thông tin!" });
                }

                // Lấy kết quả học tập gần đây (10 bài gần nhất)
                var performances = _db.Submissions
                    .Include(s => s.Assignment)
                        .ThenInclude(a => a.Subject)
                    .Where(s => s.StudentID == userId.Value && 
                               s.Assignment.SubjectID == subjectId &&
                               s.Score.HasValue)
                    .OrderByDescending(s => s.SubmittedAt)
                    .Take(10)
                    .Select(s => new StudentPerformance
                    {
                        AssignmentTitle = s.Assignment.Title,
                        Score = s.Score!.Value,
                        MaxScore = s.Assignment.MaxScore,
                        Topic = s.Assignment.Subject.SubjectName,
                        CompletedDate = s.SubmittedAt
                    })
                    .ToList();

                if (!performances.Any())
                {
                    return Json(new
                    {
                        success = false,
                        message = "Chưa có đủ dữ liệu để tạo lộ trình. Bạn cần hoàn thành ít nhất một bài tập đã được chấm điểm."
                    });
                }

                // Gọi AI
                var learningPath = await _aiService.SuggestLearningPathAsync(
                    user.FullName,
                    subject.SubjectName,
                    performances,
                    goal,
                    durationWeeks
                );

                return Json(new
                {
                    success = true,
                    path = learningPath
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi khi tạo lộ trình: " + ex.Message
                });
            }
        }
    }
}