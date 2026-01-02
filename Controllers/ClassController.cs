using ClassStudyManagement.Data;
using ClassStudyManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClassStudyManagement.Controllers
{
    public class ClassController : Controller
    {
        private readonly ApplicationDbContext _db;

        public ClassController(ApplicationDbContext db)
        {
            _db = db;
        }

        // Tạo lớp học
        public IActionResult Create()
        {
            // Kiểm tra đăng nhập
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Kiểm tra role
            string role = HttpContext.Session.GetString("Role");
            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có quyền tạo lớp học!";
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        public IActionResult Create(Classroom model)
        {
            // Kiểm tra đăng nhập
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Kiểm tra role
            string role = HttpContext.Session.GetString("Role");
            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có quyền tạo lớp học!";
                return RedirectToAction("Index", "Home");
            }

            // Validate model
            if (string.IsNullOrWhiteSpace(model.ClassName) || string.IsNullOrWhiteSpace(model.Description))
            {
                ViewBag.Error = "Vui lòng điền đầy đủ thông tin.";
                return View(model);
            }

            // Gán TeacherID từ Session
            model.TeacherID = userId.Value;

            // Tạo mã lớp ngẫu nhiên
            model.ClassCode = Guid.NewGuid().ToString().Substring(0, 8).ToUpper();

            // Lưu vào database
            _db.Classes.Add(model);
            _db.SaveChanges();

            TempData["Success"] = "Lớp học đã được tạo thành công!";
            return RedirectToAction("Index", "Home");
        }

        // Tham gia lớp
        public IActionResult Join()
        {
            // Kiểm tra đăng nhập
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        [HttpPost]
        public IActionResult Join(string code)
        {
            // Kiểm tra đăng nhập
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                ViewBag.Error = "Vui lòng nhập mã lớp!";
                return View();
            }

            var cls = _db.Classes.FirstOrDefault(c => c.ClassCode == code.ToUpper());
            if (cls == null)
            {
                ViewBag.Error = "Mã lớp không hợp lệ!";
                return View();
            }

            // Kiểm tra đã tham gia chưa
            bool alreadyJoined = _db.ClassMembers.Any(m => m.ClassID == cls.ID && m.UserID == userId.Value);
            if (alreadyJoined)
            {
                ViewBag.Error = "Bạn đã tham gia lớp học này rồi!";
                return View();
            }

            _db.ClassMembers.Add(new ClassMember
            {
                ClassID = cls.ID,
                UserID = userId.Value
            });

            _db.SaveChanges();

            TempData["Success"] = "Bạn đã tham gia lớp học thành công!";
            return RedirectToAction("Index", "Home");
        }

        // Chi tiết lớp học
        public IActionResult Details(int? ID)
        {
            // Kiểm tra đăng nhập
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }
            
            if (ID == null || ID == 0)
            {
                return NotFound();
            }

            var classroom = _db.Classes
                .Include(c => c.Teacher)
                .Include(c => c.Members)
                    .ThenInclude(m => m.User)
                .Include(c => c.ClassSubjects)
                    .ThenInclude(cs => cs.Subject)
                .FirstOrDefault(c => c.ID == ID);

            if (classroom == null)
            {
                TempData["Error"] = "Lớp học không tồn tại!";
                return RedirectToAction("Index", "Home");
            }

            return View(classroom);
        }

        // Danh sách thành viên lớp
        public IActionResult Members(int ID) 
        {
            // Kiểm tra đăng nhập
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var cls = _db.Classes.Include(c => c.Teacher).FirstOrDefault(c => c.ID == ID);

            if (cls == null)
            {
                TempData["Error"] = "Lớp học không tồn tại!";
                return RedirectToAction("Index", "Home");
            }

            var mem = _db.ClassMembers
                .Include(m => m.User)
                .Where(m => m.ClassID == ID)
                .ToList();

            ViewBag.Class = cls;
            return View(mem);
        }

        // Chỉnh sửa lớp
        public IActionResult Edit(int ID)
        {
            // Kiểm tra đăng nhập
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var cls = _db.Classes.Find(ID);
            if (cls == null)
            {
                TempData["Error"] = "Lớp học không tồn tại!";
                return RedirectToAction("Index", "Home");
            }

            // Kiểm tra quyền sở hữu
            if (cls.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa lớp học này!";
                return RedirectToAction("Index", "Home");
            }
            return View(cls);
        }

        [HttpPost]
        public IActionResult Edit(Classroom model)
        {
            // Kiểm tra đăng nhập
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var cls = _db.Classes.Find(model.ID);
            if (cls == null)
            {
                TempData["Error"] = "Lớp học không tồn tại!";
                return RedirectToAction("Index", "Home");
            }

            // Kiểm tra quyền sở hữu
            if (cls.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa lớp học này!";
                return RedirectToAction("Index", "Home");
            }

            // Cập nhật thông tin
            cls.ClassName = model.ClassName;
            cls.Description = model.Description;

            _db.Classes.Update(cls);
            _db.SaveChanges();

            TempData["Success"] = "Lớp học đã được cập nhật thành công!";
            return RedirectToAction("Index", "Home");
        }
    }
}
