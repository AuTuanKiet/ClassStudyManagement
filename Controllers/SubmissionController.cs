using ClassStudyManagement.Data;
using ClassStudyManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClassStudyManagement.Controllers
{
    public class SubmissionController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public SubmissionController(ApplicationDbContext db, IWebHostEnvironment webHostEnvironment)
        {
            _db = db;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: Nộp bài tập (Student)
        [HttpGet]
        public IActionResult Submit(int? assignmentId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Student")
            {
                TempData["Error"] = "Chỉ học sinh mới có thể nộp bài tập!";
                return RedirectToAction("Index", "Assignment");
            }

            if (assignmentId == null || assignmentId == 0)
            {
                return NotFound();
            }

            var assignment = _db.Assignments
                .Include(a => a.Subject)
                .Include(a => a.Class)
                .Include(a => a.Teacher)
                .FirstOrDefault(a => a.AssignmentID == assignmentId);

            if (assignment == null)
            {
                TempData["Error"] = "Bài tập không tồn tại!";
                return RedirectToAction("Index", "Assignment");
            }

            // Kiểm tra học sinh có thuộc lớp này không
            bool isClassMember = _db.ClassMembers
                .Any(cm => cm.ClassID == assignment.ClassID && cm.UserID == userId.Value);

            if (!isClassMember)
            {
                TempData["Error"] = "Bạn không thuộc lớp học này!";
                return RedirectToAction("Index", "Assignment");
            }

            // Kiểm tra đã nộp bài chưa
            var existingSubmission = _db.Submissions
                .FirstOrDefault(s => s.AssignmentID == assignmentId && s.StudentID == userId.Value);

            if (existingSubmission != null)
            {
                TempData["Info"] = "Bạn đã nộp bài tập này. Bạn có thể chỉnh sửa bài nộp.";
                return RedirectToAction("Edit", new { id = existingSubmission.SubmissionID });
            }

            ViewBag.Assignment = assignment;
            return View();
        }

        // POST: Nộp bài tập
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(int assignmentId, string content, IFormFile? file)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Student")
            {
                TempData["Error"] = "Chỉ học sinh mới có thể nộp bài tập!";
                return RedirectToAction("Index", "Assignment");
            }

            var assignment = _db.Assignments.Find(assignmentId);
            if (assignment == null)
            {
                TempData["Error"] = "Bài tập không tồn tại!";
                return RedirectToAction("Index", "Assignment");
            }

            // Kiểm tra học sinh có thuộc lớp này không
            bool isClassMember = _db.ClassMembers
                .Any(cm => cm.ClassID == assignment.ClassID && cm.UserID == userId.Value);

            if (!isClassMember)
            {
                TempData["Error"] = "Bạn không thuộc lớp học này!";
                return RedirectToAction("Index", "Assignment");
            }

            // Kiểm tra đã nộp chưa
            var existingSubmission = _db.Submissions
                .FirstOrDefault(s => s.AssignmentID == assignmentId && s.StudentID == userId.Value);

            if (existingSubmission != null)
            {
                TempData["Error"] = "Bạn đã nộp bài tập này rồi!";
                return RedirectToAction("Edit", new { id = existingSubmission.SubmissionID });
            }

            // Validate nội dung
            if (string.IsNullOrWhiteSpace(content))
            {
                TempData["Error"] = "Vui lòng nhập nội dung bài làm!";
                ViewBag.Assignment = _db.Assignments
                    .Include(a => a.Subject)
                    .Include(a => a.Class)
                    .Include(a => a.Teacher)
                    .FirstOrDefault(a => a.AssignmentID == assignmentId);
                return View();
            }

            // Xử lý upload file
            string? filePath = null;
            if (file != null && file.Length > 0)
            {
                // Kiểm tra kích thước file (max 10MB)
                if (file.Length > 10 * 1024 * 1024)
                {
                    TempData["Error"] = "Kích thước file không được vượt quá 10MB!";
                    ViewBag.Assignment = _db.Assignments
                        .Include(a => a.Subject)
                        .Include(a => a.Class)
                        .Include(a => a.Teacher)
                        .FirstOrDefault(a => a.AssignmentID == assignmentId);
                    return View();
                }

                // Kiểm tra định dạng file
                var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".txt", ".zip", ".rar", ".jpg", ".png" };
                var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
                
                if (!allowedExtensions.Contains(fileExtension))
                {
                    TempData["Error"] = "Định dạng file không hợp lệ! Chỉ chấp nhận: " + string.Join(", ", allowedExtensions);
                    ViewBag.Assignment = _db.Assignments
                        .Include(a => a.Subject)
                        .Include(a => a.Class)
                        .Include(a => a.Teacher)
                        .FirstOrDefault(a => a.AssignmentID == assignmentId);
                    return View();
                }

                // Lưu file
                string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "submissions");
                Directory.CreateDirectory(uploadsFolder);

                string uniqueFileName = $"{Guid.NewGuid()}_{file.FileName}";
                string fullPath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(fullPath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }

                filePath = $"/uploads/submissions/{uniqueFileName}";
            }

            // Tạo submission mới
            var submission = new Submission
            {
                AssignmentID = assignmentId,
                StudentID = userId.Value,
                Content = content,
                FilePath = filePath,
                SubmittedAt = DateTime.Now,
                Status = assignment.DueDate < DateTime.Now ? "Late" : "Submitted"
            };

            _db.Submissions.Add(submission);
            _db.SaveChanges();

            TempData["Success"] = "Nộp bài tập thành công!";
            return RedirectToAction("Details", "Assignment", new { id = assignmentId });
        }

        // GET: Chỉnh sửa bài nộp (Student)
        [HttpGet]
        public IActionResult Edit(int? id)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Student")
            {
                TempData["Error"] = "Chỉ học sinh mới có thể chỉnh sửa bài nộp!";
                return RedirectToAction("Index", "Assignment");
            }

            if (id == null || id == 0)
            {
                return NotFound();
            }

            var submission = _db.Submissions
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Subject)
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Class)
                .FirstOrDefault(s => s.SubmissionID == id);

            if (submission == null)
            {
                TempData["Error"] = "Bài nộp không tồn tại!";
                return RedirectToAction("Index", "Assignment");
            }

            if (submission.StudentID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa bài nộp này!";
                return RedirectToAction("Index", "Assignment");
            }

            // Không cho sửa nếu đã được chấm điểm
            if (submission.Score.HasValue)
            {
                TempData["Error"] = "Không thể chỉnh sửa bài nộp đã được chấm điểm!";
                return RedirectToAction("Details", "Assignment", new { id = submission.AssignmentID });
            }

            return View(submission);
        }

        // POST: Chỉnh sửa bài nộp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int submissionId, string content, IFormFile? file, bool removeFile = false)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Student")
            {
                TempData["Error"] = "Chỉ học sinh mới có thể chỉnh sửa bài nộp!";
                return RedirectToAction("Index", "Assignment");
            }

            var submission = _db.Submissions
                .Include(s => s.Assignment)
                .FirstOrDefault(s => s.SubmissionID == submissionId);

            if (submission == null)
            {
                TempData["Error"] = "Bài nộp không tồn tại!";
                return RedirectToAction("Index", "Assignment");
            }

            if (submission.StudentID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa bài nộp này!";
                return RedirectToAction("Index", "Assignment");
            }

            if (submission.Score.HasValue)
            {
                TempData["Error"] = "Không thể chỉnh sửa bài nộp đã được chấm điểm!";
                return RedirectToAction("Details", "Assignment", new { id = submission.AssignmentID });
            }

            // Validate nội dung
            if (string.IsNullOrWhiteSpace(content))
            {
                TempData["Error"] = "Vui lòng nhập nội dung bài làm!";
                return View(submission);
            }

            // Xử lý xóa file cũ
            if (removeFile && !string.IsNullOrEmpty(submission.FilePath))
            {
                string oldFilePath = Path.Combine(_webHostEnvironment.WebRootPath, submission.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(oldFilePath))
                {
                    System.IO.File.Delete(oldFilePath);
                }
                submission.FilePath = null;
            }

            // Xử lý upload file mới
            if (file != null && file.Length > 0)
            {
                // Xóa file cũ nếu có
                if (!string.IsNullOrEmpty(submission.FilePath))
                {
                    string oldFilePath = Path.Combine(_webHostEnvironment.WebRootPath, submission.FilePath.TrimStart('/'));
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                // Kiểm tra kích thước file
                if (file.Length > 10 * 1024 * 1024)
                {
                    TempData["Error"] = "Kích thước file không được vượt quá 10MB!";
                    return View(submission);
                }

                // Kiểm tra định dạng file
                var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".txt", ".zip", ".rar", ".jpg", ".png" };
                var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
                
                if (!allowedExtensions.Contains(fileExtension))
                {
                    TempData["Error"] = "Định dạng file không hợp lệ!";
                    return View(submission);
                }

                // Lưu file mới
                string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "submissions");
                Directory.CreateDirectory(uploadsFolder);

                string uniqueFileName = $"{Guid.NewGuid()}_{file.FileName}";
                string fullPath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(fullPath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }

                submission.FilePath = $"/uploads/submissions/{uniqueFileName}";
            }

            // Cập nhật nội dung
            submission.Content = content;
            submission.SubmittedAt = DateTime.Now;
            submission.Status = submission.Assignment.DueDate < DateTime.Now ? "Late" : "Submitted";

            _db.Submissions.Update(submission);
            _db.SaveChanges();

            TempData["Success"] = "Cập nhật bài nộp thành công!";
            return RedirectToAction("Details", "Assignment", new { id = submission.AssignmentID });
        }

        // GET: Xem chi tiết bài nộp
        [HttpGet]
        public IActionResult Details(int? id)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (id == null || id == 0)
            {
                return NotFound();
            }

            var submission = _db.Submissions
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Subject)
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Class)
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Teacher)
                .Include(s => s.Student)
                .FirstOrDefault(s => s.SubmissionID == id);

            if (submission == null)
            {
                return NotFound();
            }

            string? role = HttpContext.Session.GetString("Role");

            // Kiểm tra quyền xem
            if (role == "Student" && submission.StudentID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền xem bài nộp này!";
                return RedirectToAction("Index", "Assignment");
            }
            else if (role == "Teacher" && submission.Assignment.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền xem bài nộp này!";
                return RedirectToAction("Index", "Assignment");
            }

            return View(submission);
        }

        // POST: Xóa bài nộp (Student - chỉ khi chưa chấm điểm)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Student")
            {
                TempData["Error"] = "Chỉ học sinh mới có thể xóa bài nộp!";
                return RedirectToAction("Index", "Assignment");
            }

            var submission = _db.Submissions
                .Include(s => s.Assignment)
                .FirstOrDefault(s => s.SubmissionID == id);

            if (submission == null)
            {
                TempData["Error"] = "Bài nộp không tồn tại!";
                return RedirectToAction("Index", "Assignment");
            }

            if (submission.StudentID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền xóa bài nộp này!";
                return RedirectToAction("Index", "Assignment");
            }

            if (submission.Score.HasValue)
            {
                TempData["Error"] = "Không thể xóa bài nộp đã được chấm điểm!";
                return RedirectToAction("Details", "Assignment", new { id = submission.AssignmentID });
            }

            // Xóa file nếu có
            if (!string.IsNullOrEmpty(submission.FilePath))
            {
                string filePath = Path.Combine(_webHostEnvironment.WebRootPath, submission.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            int assignmentId = submission.AssignmentID;
            _db.Submissions.Remove(submission);
            _db.SaveChanges();

            TempData["Success"] = "Xóa bài nộp thành công!";
            return RedirectToAction("Details", "Assignment", new { id = assignmentId });
        }
    }
}
