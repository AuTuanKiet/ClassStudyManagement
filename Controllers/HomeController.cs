using System.Diagnostics;
using ClassStudyManagement.Models;
using ClassStudyManagement.Models.ViewModels;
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
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var viewModel = new DashboardViewModel
            {
                CurrentUser = _db.Users.Find(userId.Value)
            };

            // Lấy danh sách lớp
            viewModel.Classes = _db.Classes
                .Include(c => c.Teacher)
                .Include(c => c.Members)
                .Include(c => c.Students)
                .Where(c => c.TeacherID == userId || _db.ClassMembers.Any(m => m.UserID == userId && m.ClassID == c.ID))
                .ToList();

            if (role == "Teacher")
            {
                LoadTeacherDashboard(viewModel, userId.Value);
            }
            else if (role == "Student")
            {
                LoadStudentDashboard(viewModel, userId.Value);
            }

            return View(viewModel);
        }

        private void LoadTeacherDashboard(DashboardViewModel viewModel, int teacherId)
        {
            // Tổng số học sinh
            viewModel.TotalStudents = viewModel.Classes.Sum(c => c.Students?.Count ?? 0);

            // Bài tập đang mở
            viewModel.OpenAssignments = _db.Assignments
                .Count(a => a.TeacherID == teacherId && a.DueDate > DateTime.Now);

            // Bài chưa chấm
            viewModel.UnmarkedSubmissions = _db.Submissions
                .Include(s => s.Assignment)
                .Count(s => s.Assignment.TeacherID == teacherId && s.Score == null);

            // Tổng thông báo
            viewModel.TotalNotifications = _db.Notifications
                .Count(n => n.TeacherID == teacherId);

            // Tổng tài liệu
            viewModel.TotalMaterials = _db.LearningMaterials
                .Count(lm => lm.UploadedBy == teacherId);

            // Bài tập gần đây
            viewModel.RecentTeacherAssignments = _db.Assignments
                .Include(a => a.Subject)
                .Include(a => a.Class)
                .Include(a => a.Submissions)
                .Where(a => a.TeacherID == teacherId)
                .OrderByDescending(a => a.CreatedAt)
                .Take(5)
                .ToList();

            // Bài nộp gần đây
            viewModel.RecentSubmissions = _db.Submissions
                .Include(s => s.Assignment)
                .Include(s => s.Student)
                .Where(s => s.Assignment.TeacherID == teacherId)
                .OrderByDescending(s => s.SubmittedAt)
                .Take(5)
                .ToList();

            // Tổng quan bài chưa chấm (từ View)
            viewModel.PendingSubmissionsOverview = _db.PendingSubmissions
                .FromSqlRaw("SELECT * FROM VW_PendingSubmissions WHERE TeacherID = {0}", teacherId)
                .Where(ps => ps.Ungraded > 0)
                .OrderByDescending(ps => ps.Ungraded)
                .Take(10)
                .ToList();

            // Thống kê tiến độ chấm bài
            viewModel.GradingProgress = new Dictionary<string, int>
            {
                { "Đã chấm", _db.Submissions.Include(s => s.Assignment).Count(s => s.Assignment.TeacherID == teacherId && s.Score.HasValue) },
                { "Chưa chấm", viewModel.UnmarkedSubmissions },
                { "Tổng bài nộp", _db.Submissions.Include(s => s.Assignment).Count(s => s.Assignment.TeacherID == teacherId) }
            };

            // Thống kê số học sinh theo lớp
            viewModel.ClassStudentCounts = viewModel.Classes
                .ToDictionary(c => c.ClassName, c => c.Students?.Count ?? 0);

            // Thống kê số bài tập theo môn
            viewModel.SubjectAssignmentCounts = _db.Assignments
                .Include(a => a.Subject)
                .Where(a => a.TeacherID == teacherId)
                .GroupBy(a => a.Subject.SubjectName)
                .ToDictionary(g => g.Key, g => g.Count());

            // Thông báo gần đây
            viewModel.RecentNotifications = _db.Notifications
                .Include(n => n.Class)
                .Include(n => n.Comments)
                .Where(n => n.TeacherID == teacherId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(5)
                .ToList();
        }

        private void LoadStudentDashboard(DashboardViewModel viewModel, int studentId)
        {
            // Lấy danh sách lớp học sinh tham gia
            var studentClassIds = _db.ClassMembers
                .Where(cm => cm.UserID == studentId)
                .Select(cm => cm.ClassID)
                .ToList();

            // Deadline sắp tới (từ View)
            viewModel.UpcomingDeadlines = _db.StudentDeadlines
                .FromSqlRaw("SELECT * FROM VW_StudentDeadlines WHERE ID = {0}", studentId)
                .Where(sd => sd.DueDate > DateTime.Now)
                .OrderBy(sd => sd.DueDate)
                .Take(10)
                .ToList();

            // Trạng thái bài tập (từ View)
            viewModel.AssignmentStatusList = _db.StudentAssignmentStatuses
                .FromSqlRaw("SELECT * FROM VW_StudentAssignmentStatus WHERE StudentID = {0}", studentId)
                .OrderByDescending(sas => sas.SubmittedAt)
                .Take(10)
                .ToList();

            // Thống kê điểm số
            var gradedAssignments = viewModel.AssignmentStatusList
                .Where(sas => sas.Score.HasValue)
                .ToList();

            if (gradedAssignments.Any())
            {
                viewModel.AverageScore = Math.Round(gradedAssignments.Average(sas => sas.Score.Value), 2);
                viewModel.ExcellentCount = gradedAssignments.Count(sas => sas.Score.Value >= 8);
                viewModel.GoodCount = gradedAssignments.Count(sas => sas.Score.Value >= 6.5 && sas.Score.Value < 8);
                viewModel.AverageCount = gradedAssignments.Count(sas => sas.Score.Value >= 5 && sas.Score.Value < 6.5);
                viewModel.PoorCount = gradedAssignments.Count(sas => sas.Score.Value < 5);

                // Phân bố điểm
                viewModel.PerformanceDistribution = new Dictionary<string, int>
                {
                    { "Xuất sắc (≥8)", viewModel.ExcellentCount },
                    { "Tốt (6.5-7.9)", viewModel.GoodCount },
                    { "TB (5-6.4)", viewModel.AverageCount },
                    { "Yếu (<5)", viewModel.PoorCount }
                };
            }
            else
            {
                viewModel.AverageScore = 0;
                viewModel.PerformanceDistribution = new Dictionary<string, int>
                {
                    { "Xuất sắc (≥8)", 0 },
                    { "Tốt (6.5-7.9)", 0 },
                    { "TB (5-6.4)", 0 },
                    { "Yếu (<5)", 0 }
                };
            }

            // Bài tập gần đây
            viewModel.RecentAssignments = _db.Assignments
                .Include(a => a.Subject)
                .Include(a => a.Class)
                .Include(a => a.Submissions)
                .Where(a => studentClassIds.Contains(a.ClassID))
                .OrderByDescending(a => a.CreatedAt)
                .Take(5)
                .ToList();

            // Thông báo gần đây
            viewModel.RecentNotifications = _db.Notifications
                .Include(n => n.Class)
                .Include(n => n.Teacher)
                .Include(n => n.Comments)
                .Where(n => studentClassIds.Contains(n.ClassID))
                .OrderByDescending(n => n.CreatedAt)
                .Take(5)
                .ToList();

            // Tài liệu gần đây
            viewModel.RecentMaterials = _db.LearningMaterials
                .Include(lm => lm.Subject)
                .Include(lm => lm.Class)
                .Include(lm => lm.Uploader)
                .Where(lm => studentClassIds.Contains(lm.ClassID))
                .OrderByDescending(lm => lm.UploadedAt)
                .Take(5)
                .ToList();

            // Thống kê bài tập
            var allAssignments = _db.Assignments
                .Include(a => a.Submissions)
                .Where(a => studentClassIds.Contains(a.ClassID))
                .ToList();

            viewModel.CompletedAssignments = allAssignments
                .Count(a => a.Submissions.Any(s => s.StudentID == studentId && s.Status == "Submitted"));

            viewModel.PendingAssignments = allAssignments
                .Count(a => !a.Submissions.Any(s => s.StudentID == studentId) && a.DueDate > DateTime.Now);

            viewModel.OverdueAssignments = allAssignments
                .Count(a => !a.Submissions.Any(s => s.StudentID == studentId) && a.DueDate <= DateTime.Now);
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
