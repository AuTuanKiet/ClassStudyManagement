using ClassStudyManagement.Data;
using ClassStudyManagement.Models;
using ClassStudyManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ClassStudyManagement.Controllers
{
    public class AssignmentController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IAIService _aiService;

        public AssignmentController(ApplicationDbContext db, IAIService aiService)
        {
            _db = db;
            _aiService = aiService;
        }

        // GET: Danh sách bài tập
        public IActionResult Index(int? classId, int? subjectId, string status)
        {
            // Kiểm tra đăng nhập
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            string? role = HttpContext.Session.GetString("Role");
            IQueryable<Assignment> query = _db.Assignments
                .Include(a => a.Subject)
                .Include(a => a.Class)
                .Include(a => a.Teacher)
                .Include(a => a.Submissions)
                    .ThenInclude(s => s.Student);

            if (role == "Teacher")
            {
                // Teacher chỉ xem bài tập của mình
                query = query.Where(a => a.TeacherID == userId.Value);
            }
            else if (role == "Student")
            {
                // Student xem bài tập của các lớp mình tham gia
                var studentClassIds = _db.ClassMembers
                    .Where(cm => cm.UserID == userId.Value)
                    .Select(cm => cm.ClassID)
                    .ToList();

                query = query.Where(a => studentClassIds.Contains(a.ClassID));
            }

            // Lọc theo lớp
            if (classId.HasValue)
            {
                query = query.Where(a => a.ClassID == classId.Value);
                ViewBag.FilteredClass = _db.Classes.Find(classId.Value);
            }

            // Lọc theo môn học
            if (subjectId.HasValue)
            {
                query = query.Where(a => a.SubjectID == subjectId.Value);
                ViewBag.FilteredSubject = _db.Subjects.Find(subjectId.Value);
            }

            var assignments = query.OrderByDescending(a => a.CreatedAt).ToList();

            // Lọc theo trạng thái
            if (!string.IsNullOrEmpty(status))
            {
                var now = DateTime.Now;
                assignments = status.ToLower() switch
                {
                    "upcoming" => assignments.Where(a => a.DueDate > now && a.DueDate <= now.AddDays(3)).ToList(),
                    "active" => assignments.Where(a => a.DueDate > now).ToList(),
                    "overdue" => assignments.Where(a => a.DueDate <= now).ToList(),
                    "submitted" => assignments.Where(a => a.Submissions != null && a.Submissions.Any(s => s.StudentID == userId.Value)).ToList(),
                    "not-submitted" => assignments.Where(a => a.Submissions == null || !a.Submissions.Any(s => s.StudentID == userId.Value)).ToList(),
                    "graded" => assignments.Where(a => a.Submissions != null && a.Submissions.Any(s => s.StudentID == userId.Value && s.Score.HasValue)).ToList(),
                    _ => assignments
                };
                ViewBag.SelectedStatus = status;
            }

            // Lấy danh sách lớp và môn học cho filter
            if (role == "Teacher")
            {
                ViewBag.Classes = _db.Classes.Where(c => c.TeacherID == userId.Value).ToList();
                ViewBag.Subjects = _db.Subjects.Where(s => s.TeacherID == userId.Value).ToList();
            }
            else
            {
                var studentClassIds = _db.ClassMembers
                    .Where(cm => cm.UserID == userId.Value)
                    .Select(cm => cm.ClassID)
                    .ToList();
                ViewBag.Classes = _db.Classes.Where(c => studentClassIds.Contains(c.ID)).ToList();
                
                var classSubjectIds = _db.ClassSubjects
                    .Where(cs => studentClassIds.Contains(cs.ClassID))
                    .Select(cs => cs.SubjectID)
                    .Distinct()
                    .ToList();
                ViewBag.Subjects = _db.Subjects.Where(s => classSubjectIds.Contains(s.SubjectID)).ToList();
            }

            return View(assignments);
        }

        // GET: Tạo bài tập mới (chỉ Teacher)
        [HttpGet]
        public IActionResult Create()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể tạo bài tập!";
                return RedirectToAction("Index");
            }

            // Lấy danh sách môn học của teacher
            ViewBag.Subjects = new SelectList(
                _db.Subjects.Where(s => s.TeacherID == userId.Value).ToList(),
                "SubjectID",
                "SubjectName"
            );

            // Lấy danh sách lớp của teacher
            ViewBag.Classes = new SelectList(
                _db.Classes.Where(c => c.TeacherID == userId.Value).ToList(),
                "ID",
                "ClassName"
            );

            return View();
        }

        // POST: Tạo bài tập mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Assignment assignment)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể tạo bài tập!";
                return RedirectToAction("Index");
            }

            // Xóa validation errors cho các navigation properties
            ModelState.Remove("Subject");
            ModelState.Remove("Class");
            ModelState.Remove("Teacher");
            ModelState.Remove("Submissions");

            if (ModelState.IsValid)
            {
                // Kiểm tra teacher có quyền với môn học và lớp không
                var subject = _db.Subjects.Find(assignment.SubjectID);
                var classroom = _db.Classes.Find(assignment.ClassID);

                if (subject == null || classroom == null)
                {
                    TempData["Error"] = "Môn học hoặc lớp học không tồn tại!";
                    return View(assignment);
                }

                if (subject.TeacherID != userId.Value || classroom.TeacherID != userId.Value)
                {
                    TempData["Error"] = "Bạn không có quyền tạo bài tập cho môn học hoặc lớp này!";
                    return View(assignment);
                }

                // Kiểm tra DueDate phải sau ngày hiện tại
                if (assignment.DueDate <= DateTime.Now)
                {
                    TempData["Error"] = "Hạn nộp phải sau thời gian hiện tại!";
                    ViewBag.Subjects = new SelectList(
                        _db.Subjects.Where(s => s.TeacherID == userId.Value).ToList(),
                        "SubjectID",
                        "SubjectName",
                        assignment.SubjectID
                    );
                    ViewBag.Classes = new SelectList(
                        _db.Classes.Where(c => c.TeacherID == userId.Value).ToList(),
                        "ID",
                        "ClassName",
                        assignment.ClassID
                    );
                    return View(assignment);
                }

                assignment.TeacherID = userId.Value;
                assignment.CreatedAt = DateTime.Now;
                assignment.IsAIGenerated = false;

                _db.Assignments.Add(assignment);
                _db.SaveChanges();

                TempData["Success"] = "Tạo bài tập thành công!";
                return RedirectToAction("Index");
            }

            // Nếu validation fail, load lại dropdowns
            ViewBag.Subjects = new SelectList(
                _db.Subjects.Where(s => s.TeacherID == userId.Value).ToList(),
                "SubjectID",
                "SubjectName",
                assignment.SubjectID
            );
            ViewBag.Classes = new SelectList(
                _db.Classes.Where(c => c.TeacherID == userId.Value).ToList(),
                "ID",
                "ClassName",
                assignment.ClassID
            );

            return View(assignment);
        }

        // GET: Chi tiết bài tập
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

            var assignment = _db.Assignments
                .Include(a => a.Subject)
                .Include(a => a.Class)
                .Include(a => a.Teacher)
                .Include(a => a.Submissions)
                    .ThenInclude(s => s.Student)
                .FirstOrDefault(a => a.AssignmentID == id);

            if (assignment == null)
            {
                return NotFound();
            }

            return View(assignment);
        }

        // GET: Chỉnh sửa bài tập (chỉ Teacher)
        [HttpGet]
        public IActionResult Edit(int? id)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể chỉnh sửa bài tập!";
                return RedirectToAction("Index");
            }

            if (id == null || id == 0)
            {
                return NotFound();
            }

            var assignment = _db.Assignments.Find(id);

            if (assignment == null)
            {
                return NotFound();
            }

            if (assignment.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa bài tập này!";
                return RedirectToAction("Index");
            }

            ViewBag.Subjects = new SelectList(
                _db.Subjects.Where(s => s.TeacherID == userId.Value).ToList(),
                "SubjectID",
                "SubjectName",
                assignment.SubjectID
            );
            ViewBag.Classes = new SelectList(
                _db.Classes.Where(c => c.TeacherID == userId.Value).ToList(),
                "ID",
                "ClassName",
                assignment.ClassID
            );

            return View(assignment);
        }

        // POST: Chỉnh sửa bài tập
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Assignment assignment)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể chỉnh sửa bài tập!";
                return RedirectToAction("Index");
            }

            var existingAssignment = _db.Assignments.AsNoTracking()
                .FirstOrDefault(a => a.AssignmentID == assignment.AssignmentID);

            if (existingAssignment == null)
            {
                return NotFound();
            }

            if (existingAssignment.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa bài tập này!";
                return RedirectToAction("Index");
            }

            ModelState.Remove("Subject");
            ModelState.Remove("Class");
            ModelState.Remove("Teacher");
            ModelState.Remove("Submissions");

            if (ModelState.IsValid)
            {
                assignment.TeacherID = userId.Value;
                assignment.CreatedAt = existingAssignment.CreatedAt;
                assignment.IsAIGenerated = existingAssignment.IsAIGenerated;

                _db.Assignments.Update(assignment);
                _db.SaveChanges();

                TempData["Success"] = "Cập nhật bài tập thành công!";
                return RedirectToAction("Index");
            }

            ViewBag.Subjects = new SelectList(
                _db.Subjects.Where(s => s.TeacherID == userId.Value).ToList(),
                "SubjectID",
                "SubjectName",
                assignment.SubjectID
            );
            ViewBag.Classes = new SelectList(
                _db.Classes.Where(c => c.TeacherID == userId.Value).ToList(),
                "ID",
                "ClassName",
                assignment.ClassID
            );

            return View(assignment);
        }

        // POST: Xóa bài tập (chỉ Teacher)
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

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể xóa bài tập!";
                return RedirectToAction("Index");
            }

            var assignment = _db.Assignments.Find(id);

            if (assignment == null)
            {
                TempData["Error"] = "Bài tập không tồn tại!";
                return RedirectToAction("Index");
            }

            if (assignment.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền xóa bài tập này!";
                return RedirectToAction("Index");
            }

            _db.Assignments.Remove(assignment);
            _db.SaveChanges();

            TempData["Success"] = "Xóa bài tập thành công!";
            return RedirectToAction("Index");
        }

        // GET: Xem danh sách bài nộp của bài tập (Teacher)
        [HttpGet]
        public IActionResult Submissions(int? id) // ĐỔI TÊN TỪ "Submission" THÀNH "Submissions"
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể xem bài nộp!";
                return RedirectToAction("Index");
            }

            if (id == null || id == 0)
            {
                return NotFound();
            }

            var assignment = _db.Assignments
                .Include(a => a.Subject)
                .Include(a => a.Class)
                .Include(a => a.Submissions)
                    .ThenInclude(s => s.Student)
                .FirstOrDefault(a => a.AssignmentID == id);

            if (assignment == null)
            {
                return NotFound();
            }

            if (assignment.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền xem bài nộp của bài tập này!";
                return RedirectToAction("Index");
            }
            
            return View(assignment); // Sẽ tự động tìm Submissions.cshtml
        }

        // GET: Chấm điểm bài nộp (Teacher)
        [HttpGet]
        public IActionResult Grade(int? submissionId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể chấm điểm!";
                return RedirectToAction("Index");
            }

            if (submissionId == null || submissionId == 0)
            {
                return NotFound();
            }
            var submission = _db.Submissions
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Subject)
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Class)
                .Include(s => s.Student)
                .FirstOrDefault(s => s.SubmissionID == submissionId);

            if (submission == null)
            {
                return NotFound();
            }

            if (submission.Assignment.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chấm điểm bài nộp này!";
                return RedirectToAction("Index");
            }

            return View(submission);
        }

        // POST: Chấm điểm bài nộp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Grade(int submissionId, double score, string? feedback)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể chấm điểm!";
                return RedirectToAction("Index");
            }
            var submission = _db.Submissions
                .Include(s => s.Assignment)
                .FirstOrDefault(s => s.SubmissionID == submissionId);

            if (submission == null)
            {
                TempData["Error"] = "Bài nộp không tồn tại!";
                return RedirectToAction("Index");
            }

            if (submission.Assignment.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chấm điểm bài nộp này!";
                return RedirectToAction("Index");
            }

            // Validate điểm
            if (score < 0 || score > submission.Assignment.MaxScore)
            {
                TempData["Error"] = $"Điểm phải nằm trong khoảng từ 0 đến {submission.Assignment.MaxScore}!";
                return RedirectToAction("Grade", new { submissionId = submissionId });
            }

            // Cập nhật điểm và phản hồi
            submission.Score = score;
            submission.Feedback = feedback;
            submission.GradedAt = DateTime.Now;
            submission.Status = "Graded";

            _db.Submissions.Update(submission);
            _db.SaveChanges();

            TempData["Success"] = "Chấm điểm bài nộp thành công!";
            return RedirectToAction("Submissions", new { id = submission.AssignmentID });
        }

        // POST: Xóa điểm đã chấm (Teacher)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveGrade(int submissionId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể xóa điểm!";
                return RedirectToAction("Index");
            }
            var submission = _db.Submissions
                .Include(s => s.Assignment)
                .FirstOrDefault(s => s.SubmissionID == submissionId);

            if (submission == null)
            {
                TempData["Error"] = "Bài nộp không tồn tại!";
                return RedirectToAction("Index");
            }

            if (submission.Assignment.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền xóa điểm bài nộp này!";
                return RedirectToAction("Index");
            }

            // Xóa điểm
            submission.Score = null;
            submission.Feedback = null;
            submission.GradedAt = null;
            submission.Status = submission.Assignment.DueDate < submission.SubmittedAt ? "Late" : "Submitted";

            _db.Submissions.Update(submission);
            _db.SaveChanges();

            TempData["Success"] = "Xóa điểm bài nộp thành công!";
            return RedirectToAction("Submissions", new { id = submission.AssignmentID });
        }

        // GET: AI Suggest Assignments (Teacher)
        [HttpGet]
        public IActionResult AISuggest()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể sử dụng tính năng AI!";
                return RedirectToAction("Index");
            }

            // Lấy danh sách môn học của teacher
            ViewBag.Subjects = _db.Subjects
                .Where(s => s.TeacherID == userId.Value)
                .ToList();

            return View();
        }

        // POST: Get AI Suggestions
        [HttpPost]
        public async Task<IActionResult> GetAISuggestions(int subjectId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập!" });
            }

            if (role != "Teacher")
            {
                return Json(new { success = false, message = "Chỉ giáo viên mới có thể sử dụng tính năng này!" });
            }

            var subject = _db.Subjects.Find(subjectId);
            if (subject == null || subject.TeacherID != userId.Value)
            {
                return Json(new { success = false, message = "Không tìm thấy môn học!" });
            }

            try
            {
                var suggestions = await _aiService.SuggestAssignmentsAsync(
                    subject.SubjectName, 
                    subject.Description,
                    5
                );

                return Json(new { success = true, suggestions = suggestions });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi khi gọi AI: " + ex.Message });
            }
        }

        // POST: Create Assignment from AI Suggestion
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateFromAI(int subjectId, int classId, string title, string description, int estimatedDays)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể tạo bài tập!";
                return RedirectToAction("Index");
            }

            var subject = _db.Subjects.Find(subjectId);
            var classroom = _db.Classes.Find(classId);

            if (subject == null || classroom == null)
            {
                TempData["Error"] = "Môn học hoặc lớp học không tồn tại!";
                return RedirectToAction("AISuggest");
            }

            if (subject.TeacherID != userId.Value || classroom.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền tạo bài tập cho môn học hoặc lớp này!";
                return RedirectToAction("AISuggest");
            }

            var assignment = new Assignment
            {
                SubjectID = subjectId,
                ClassID = classId,
                TeacherID = userId.Value,
                Title = title,
                Description = description,
                DueDate = DateTime.Now.AddDays(estimatedDays),
                MaxScore = 10,
                CreatedAt = DateTime.Now,
                IsAIGenerated = true
            };

            _db.Assignments.Add(assignment);
            _db.SaveChanges();

            TempData["Success"] = "Đã tạo bài tập từ gợi ý AI thành công!";
            return RedirectToAction("Details", new { id = assignment.AssignmentID });
        }

        // GET: AI Generate Questions
        [HttpGet]
        public IActionResult AIGenerateQuestions()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể sử dụng tính năng AI!";
                return RedirectToAction("Index");
            }

            return View();
        }

        // POST: Generate Questions with AI
        [HttpPost]
        public async Task<IActionResult> GenerateQuestions(string topic, string difficulty, int count = 10)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập!" });
            }

            if (role != "Teacher")
            {
                return Json(new { success = false, message = "Chỉ giáo viên mới có thể sử dụng tính năng này!" });
            }

            try
            {
                var questions = await _aiService.GenerateQuestionsAsync(topic, difficulty, count);
                return Json(new { success = true, questions = questions });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi khi tạo câu hỏi: " + ex.Message });
            }
        }

        // GET: AI Grade - Giao diện AI chấm bài
        [HttpGet]
        public IActionResult AIGrade(int? submissionId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể sử dụng tính năng AI chấm bài!";
                return RedirectToAction("Index");
            }

            if (submissionId == null || submissionId == 0)
            {
                return NotFound();
            }

            var submission = _db.Submissions
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Subject)
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Class)
                .Include(s => s.Student)
                .FirstOrDefault(s => s.SubmissionID == submissionId);

            if (submission == null)
            {
                return NotFound();
            }

            if (submission.Assignment.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền AI chấm bài nộp này!";
                return RedirectToAction("Index");
            }

            return View(submission);
        }

        // POST: AI Grade - Gọi API AI để chấm bài
        [HttpPost]
        public async Task<IActionResult> GetAIGrading(int submissionId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập!" });
            }

            if (role != "Teacher")
            {
                return Json(new { success = false, message = "Chỉ giáo viên mới có thể sử dụng tính năng này!" });
            }

            var submission = _db.Submissions
                .Include(s => s.Assignment)
                .FirstOrDefault(s => s.SubmissionID == submissionId);

            if (submission == null)
            {
                return Json(new { success = false, message = "Không tìm thấy bài nộp!" });
            }

            if (submission.Assignment.TeacherID != userId.Value)
            {
                return Json(new { success = false, message = "Bạn không có quyền AI chấm bài này!" });
            }

            try
            {
                var gradingResult = await _aiService.GradeSubmissionAsync(
                    submission.Assignment.Title,
                    submission.Assignment.Description,
                    submission.Content,
                    submission.Assignment.MaxScore
                );

                return Json(new
                {
                    success = true,
                    result = gradingResult
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi khi gọi AI: " + ex.Message
                });
            }
        }

        // POST: Apply AI Grading - Áp dụng điểm AI đề xuất
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ApplyAIGrading(int submissionId, double score, string feedback)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể chấm điểm!";
                return RedirectToAction("Index");
            }

            var submission = _db.Submissions
                .Include(s => s.Assignment)
                .FirstOrDefault(s => s.SubmissionID == submissionId);

            if (submission == null)
            {
                TempData["Error"] = "Bài nộp không tồn tại!";
                return RedirectToAction("Index");
            }

            if (submission.Assignment.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chấm điểm bài nộp này!";
                return RedirectToAction("Index");
            }

            // Validate điểm
            if (score < 0 || score > submission.Assignment.MaxScore)
            {
                TempData["Error"] = $"Điểm phải nằm trong khoảng từ 0 đến {submission.Assignment.MaxScore}!";
                return RedirectToAction("AIGrade", new { submissionId = submissionId });
            }

            // Cập nhật điểm và feedback
            submission.Score = score;
            submission.Feedback = feedback;
            submission.GradedAt = DateTime.Now;
            submission.Status = "Graded";

            _db.Submissions.Update(submission);
            _db.SaveChanges();

            TempData["Success"] = "Đã áp dụng điểm AI và chấm bài thành công!";
            return RedirectToAction("Submissions", new { id = submission.AssignmentID });
        }

        // GET: Check Plagiarism - Giao diện kiểm tra đạo văn
        [HttpGet]
        public IActionResult CheckPlagiarism(int? submissionId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể kiểm tra đạo văn!";
                return RedirectToAction("Index");
            }

            if (submissionId == null || submissionId == 0)
            {
                return NotFound();
            }

            var submission = _db.Submissions
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Subject)
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Class)
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Submissions)
                        .ThenInclude(s => s.Student)
                .Include(s => s.Student)
                .FirstOrDefault(s => s.SubmissionID == submissionId);

            if (submission == null)
            {
                return NotFound();
            }

            if (submission.Assignment.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền kiểm tra đạo văn cho bài này!";
                return RedirectToAction("Index");
            }

            return View(submission);
        }

        // POST: Get Plagiarism Check - Gọi API AI để kiểm tra
        [HttpPost]
        public async Task<IActionResult> GetPlagiarismCheck(int submissionId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập!" });
            }

            if (role != "Teacher")
            {
                return Json(new { success = false, message = "Chỉ giáo viên mới có thể sử dụng tính năng này!" });
            }

            var submission = _db.Submissions
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Submissions)
                .FirstOrDefault(s => s.SubmissionID == submissionId);

            if (submission == null)
            {
                return Json(new { success = false, message = "Không tìm thấy bài nộp!" });
            }

            if (submission.Assignment.TeacherID != userId.Value)
            {
                return Json(new { success = false, message = "Bạn không có quyền kiểm tra bài này!" });
            }

            try
            {
                // Lấy tất cả bài nộp khác của cùng bài tập
                var otherSubmissions = submission.Assignment.Submissions
                    .Where(s => s.SubmissionID != submissionId)
                    .Select(s => s.Content)
                    .ToList();

                if (!otherSubmissions.Any())
                {
                    return Json(new
                    {
                        success = false,
                        message = "Không có bài nộp nào khác để so sánh. Cần ít nhất 2 bài để kiểm tra đạo văn."
                    });
                }

                var plagiarismResult = await _aiService.CheckPlagiarismAsync(
                    submission.Content,
                    otherSubmissions
                );

                return Json(new
                {
                    success = true,
                    result = plagiarismResult
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi khi kiểm tra đạo văn: " + ex.Message
                });
            }
        }

        // GET: Get Classes By Subject - API endpoint cho dropdown
        [HttpGet]
        public IActionResult GetClassesBySubject(int subjectId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập!" });
            }

            if (role != "Teacher")
            {
                return Json(new { success = false, message = "Chỉ giáo viên mới có thể sử dụng tính năng này!" });
            }

            // Lấy danh sách lớp đã được gán môn học này và thuộc về teacher
            var classes = _db.ClassSubjects
                .Where(cs => cs.SubjectID == subjectId)
                .Include(cs => cs.Class)
                .Where(cs => cs.Class.TeacherID == userId.Value)
                .Select(cs => new
                {
                    id = cs.ClassID,
                    name = cs.Class.ClassName
                })
                .ToList();

            return Json(new { success = true, classes = classes });
        }
    }
}
