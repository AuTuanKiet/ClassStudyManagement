using ClassStudyManagement.Data;
using ClassStudyManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ClassStudyManagement.Controllers
{
    public class SubjectController : Controller
    {
        private readonly ApplicationDbContext _db;

        public SubjectController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: Xem danh sách môn học
        public IActionResult Index()
        {
            // Kiểm tra đăng nhập
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            string role = HttpContext.Session.GetString("Role");
            
            IEnumerable<Subject> subjects;
            
            if (role == "Teacher")
            {
                // Teacher chỉ xem môn học của mình
                subjects = _db.Subjects
                    .Include(s => s.Teacher)
                    .Where(s => s.TeacherID == userId.Value)
                    .OrderByDescending(s => s.CreatedAt)
                    .ToList();
            }
            else
            {
                // Student xem tất cả môn học
                subjects = _db.Subjects
                    .Include(s => s.Teacher)
                    .OrderByDescending(s => s.CreatedAt)
                    .ToList();
            }

            return View(subjects);
        }

        // GET: Tạo môn học mới (chỉ Teacher)
        [HttpGet]
        public IActionResult Create()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể tạo môn học!";
                return RedirectToAction("Index");
            }

            return View();
        }

        // POST: Tạo môn học mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Subject subject)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể tạo môn học!";
                return RedirectToAction("Index");
            }

            if (ModelState.IsValid)
            {
                subject.TeacherID = userId.Value;
                subject.CreatedAt = DateTime.Now;

                _db.Subjects.Add(subject);
                _db.SaveChanges();

                TempData["Success"] = "Tạo môn học thành công!";
                return RedirectToAction("Index");
            }

            return View(subject);
        }

        // GET: Chỉnh sửa môn học (chỉ Teacher)
        [HttpGet]
        public IActionResult Edit(int? id)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể chỉnh sửa môn học!";
                return RedirectToAction("Index");
            }

            if (id == null || id == 0)
            {
                return NotFound();
            }

            var subject = _db.Subjects.Find(id);

            if (subject == null)
            {
                return NotFound();
            }

            // Kiểm tra teacher có quyền chỉnh sửa môn học này không
            if (subject.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa môn học này!";
                return RedirectToAction("Index");
            }

            return View(subject);
        }

        // POST: Chỉnh sửa môn học
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Subject subject)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể chỉnh sửa môn học!";
                return RedirectToAction("Index");
            }

            var existingSubject = _db.Subjects.AsNoTracking().FirstOrDefault(s => s.SubjectID == subject.SubjectID);
            if (existingSubject == null)
            {
                return NotFound();
            }

            if (existingSubject.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa môn học này!";
                return RedirectToAction("Index");
            }

            if (ModelState.IsValid)
            {
                subject.TeacherID = userId.Value;
                subject.CreatedAt = existingSubject.CreatedAt;

                _db.Subjects.Update(subject);
                _db.SaveChanges();

                TempData["Success"] = "Cập nhật môn học thành công!";
                return RedirectToAction("Index");
            }

            return View(subject);
        }

        // GET: Gán môn học vào lớp (chỉ Teacher)
        [HttpGet]
        public IActionResult AssignToClass(int? id)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể gán môn học!";
                return RedirectToAction("Index");
            }

            if (id == null || id == 0)
            {
                return NotFound();
            }

            var subject = _db.Subjects.Find(id);
            if (subject == null)
            {
                return NotFound();
            }

            if (subject.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền gán môn học này!";
                return RedirectToAction("Index");
            }

            // Lấy danh sách lớp của teacher
            var teacherClasses = _db.Classes
                .Where(c => c.TeacherID == userId.Value)
                .ToList();

            // Lấy danh sách lớp đã được gán môn học này
            var assignedClassIds = _db.ClassSubjects
                .Where(cs => cs.SubjectID == id.Value)
                .Select(cs => cs.ClassID)
                .ToList();

            // Tạo SelectList với các lớp chưa được gán
            ViewBag.ClassList = new SelectList(
                teacherClasses.Where(c => !assignedClassIds.Contains(c.ID)),
                "ID",
                "ClassName"
            );

            ViewBag.SubjectName = subject.SubjectName;
            ViewBag.SubjectID = id.Value;

            return View();
        }

        // POST: Gán môn học vào lớp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AssignToClass(int subjectId, int classId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể gán môn học!";
                return RedirectToAction("Index");
            }

            var subject = _db.Subjects.Find(subjectId);
            var classRoom = _db.Classes.Find(classId);

            if (subject == null || classRoom == null)
            {
                TempData["Error"] = "Môn học hoặc lớp học không tồn tại!";
                return RedirectToAction("Index");
            }

            if (subject.TeacherID != userId.Value || classRoom.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền thực hiện hành động này!";
                return RedirectToAction("Index");
            }

            // Kiểm tra đã gán chưa
            var existingAssignment = _db.ClassSubjects
                .FirstOrDefault(cs => cs.ClassID == classId && cs.SubjectID == subjectId);

            if (existingAssignment != null)
            {
                TempData["Error"] = "Môn học đã được gán vào lớp này rồi!";
                return RedirectToAction("AssignToClass", new { id = subjectId });
            }

            var classSubject = new ClassSubject
            {
                ClassID = classId,
                SubjectID = subjectId
            };

            _db.ClassSubjects.Add(classSubject);
            _db.SaveChanges();

            TempData["Success"] = $"Đã gán môn học '{subject.SubjectName}' vào lớp '{classRoom.ClassName}' thành công!";
            return RedirectToAction("Index");
        }

        // GET: Xem chi tiết môn học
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

            var subject = _db.Subjects
                .Include(s => s.Teacher)
                .Include(s => s.ClassSubjects)
                    .ThenInclude(cs => cs.Class)
                .FirstOrDefault(s => s.SubjectID == id);

            if (subject == null)
            {
                return NotFound();
            }

            return View(subject);
        }
    }
}
