using ClassStudyManagement.Data;
using ClassStudyManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ClassStudyManagement.Controllers
{
    public class NotificationController : Controller
    {
        private readonly ApplicationDbContext _db;

        public NotificationController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: Danh sách thông báo
        public IActionResult Index(int? classId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            string? role = HttpContext.Session.GetString("Role");
            IQueryable<Notification> query = _db.Notifications
                .Include(n => n.Class)
                .Include(n => n.Teacher)
                .Include(n => n.Comments);

            if (role == "Teacher")
            {
                query = query.Where(n => n.TeacherID == userId.Value);
            }
            else if (role == "Student")
            {
                var studentClassIds = _db.ClassMembers
                    .Where(cm => cm.UserID == userId.Value)
                    .Select(cm => cm.ClassID)
                    .ToList();

                query = query.Where(n => studentClassIds.Contains(n.ClassID));
            }

            if (classId.HasValue)
            {
                query = query.Where(n => n.ClassID == classId.Value);
                ViewBag.FilteredClass = _db.Classes.Find(classId.Value);
            }

            var notifications = query.OrderByDescending(n => n.CreatedAt).ToList();

            if (role == "Teacher")
            {
                ViewBag.Classes = _db.Classes.Where(c => c.TeacherID == userId.Value).ToList();
            }
            else
            {
                var studentClassIds = _db.ClassMembers
                    .Where(cm => cm.UserID == userId.Value)
                    .Select(cm => cm.ClassID)
                    .ToList();
                ViewBag.Classes = _db.Classes.Where(c => studentClassIds.Contains(c.ID)).ToList();
            }

            return View(notifications);
        }

        // GET: Tạo thông báo mới (chỉ Teacher)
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
                TempData["Error"] = "Chỉ giáo viên mới có thể tạo thông báo!";
                return RedirectToAction("Index");
            }

            ViewBag.Classes = new SelectList(
                _db.Classes.Where(c => c.TeacherID == userId.Value).ToList(),
                "ID",
                "ClassName"
            );

            return View();
        }

        // POST: Tạo thông báo mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Notification notification)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể tạo thông báo!";
                return RedirectToAction("Index");
            }

            ModelState.Remove("Class");
            ModelState.Remove("Teacher");
            ModelState.Remove("Comments");

            if (ModelState.IsValid)
            {
                var classroom = _db.Classes.Find(notification.ClassID);

                if (classroom == null)
                {
                    TempData["Error"] = "Lớp học không tồn tại!";
                    return View(notification);
                }

                if (classroom.TeacherID != userId.Value)
                {
                    TempData["Error"] = "Bạn không có quyền tạo thông báo cho lớp này!";
                    return View(notification);
                }

                notification.TeacherID = userId.Value;
                notification.CreatedAt = DateTime.Now;

                _db.Notifications.Add(notification);
                _db.SaveChanges();

                TempData["Success"] = "Tạo thông báo thành công!";
                return RedirectToAction("Index");
            }

            ViewBag.Classes = new SelectList(
                _db.Classes.Where(c => c.TeacherID == userId.Value).ToList(),
                "ID",
                "ClassName",
                notification.ClassID
            );

            return View(notification);
        }

        // GET: Chi tiết thông báo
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

            var notification = _db.Notifications
                .Include(n => n.Class)
                .Include(n => n.Teacher)
                .Include(n => n.Comments)
                    .ThenInclude(c => c.User)
                .FirstOrDefault(n => n.NotificationID == id);

            if (notification == null)
            {
                return NotFound();
            }

            return View(notification);
        }

        // GET: Chỉnh sửa thông báo (chỉ Teacher)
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
                TempData["Error"] = "Chỉ giáo viên mới có thể chỉnh sửa thông báo!";
                return RedirectToAction("Index");
            }

            if (id == null || id == 0)
            {
                return NotFound();
            }

            var notification = _db.Notifications.Find(id);

            if (notification == null)
            {
                return NotFound();
            }

            if (notification.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa thông báo này!";
                return RedirectToAction("Index");
            }

            ViewBag.Classes = new SelectList(
                _db.Classes.Where(c => c.TeacherID == userId.Value).ToList(),
                "ID",
                "ClassName",
                notification.ClassID
            );

            return View(notification);
        }

        // POST: Chỉnh sửa thông báo
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Notification notification)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể chỉnh sửa thông báo!";
                return RedirectToAction("Index");
            }

            var existingNotification = _db.Notifications.AsNoTracking()
                .FirstOrDefault(n => n.NotificationID == notification.NotificationID);

            if (existingNotification == null)
            {
                return NotFound();
            }

            if (existingNotification.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa thông báo này!";
                return RedirectToAction("Index");
            }

            ModelState.Remove("Class");
            ModelState.Remove("Teacher");
            ModelState.Remove("Comments");

            if (ModelState.IsValid)
            {
                notification.TeacherID = userId.Value;
                notification.CreatedAt = existingNotification.CreatedAt;

                _db.Notifications.Update(notification);
                _db.SaveChanges();

                TempData["Success"] = "Cập nhật thông báo thành công!";
                return RedirectToAction("Index");
            }

            ViewBag.Classes = new SelectList(
                _db.Classes.Where(c => c.TeacherID == userId.Value).ToList(),
                "ID",
                "ClassName",
                notification.ClassID
            );

            return View(notification);
        }

        // POST: Xóa thông báo (chỉ Teacher)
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
                TempData["Error"] = "Chỉ giáo viên mới có thể xóa thông báo!";
                return RedirectToAction("Index");
            }

            var notification = _db.Notifications.Find(id);

            if (notification == null)
            {
                TempData["Error"] = "Thông báo không tồn tại!";
                return RedirectToAction("Index");
            }

            if (notification.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền xóa thông báo này!";
                return RedirectToAction("Index");
            }

            _db.Notifications.Remove(notification);
            _db.SaveChanges();

            TempData["Success"] = "Xóa thông báo thành công!";
            return RedirectToAction("Index");
        }

        // POST: Thêm bình luận
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddComment(int notificationId, string content)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                TempData["Error"] = "Nội dung bình luận không được để trống!";
                return RedirectToAction("Details", new { id = notificationId });
            }

            var notification = _db.Notifications.Find(notificationId);
            if (notification == null)
            {
                TempData["Error"] = "Thông báo không tồn tại!";
                return RedirectToAction("Index");
            }

            var comment = new NotificationComment
            {
                NotificationID = notificationId,
                UserID = userId.Value,
                Content = content,
                CreatedAt = DateTime.Now
            };

            _db.NotificationComments.Add(comment);
            _db.SaveChanges();

            TempData["Success"] = "Đã thêm bình luận!";
            return RedirectToAction("Details", new { id = notificationId });
        }

        // POST: Chỉnh sửa bình luận
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditComment(int commentId, string content)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var comment = _db.NotificationComments.Find(commentId);
            if (comment == null)
            {
                TempData["Error"] = "Bình luận không tồn tại!";
                return RedirectToAction("Index");
            }

            if (comment.UserID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa bình luận này!";
                return RedirectToAction("Details", new { id = comment.NotificationID });
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                TempData["Error"] = "Nội dung bình luận không được để trống!";
                return RedirectToAction("Details", new { id = comment.NotificationID });
            }

            comment.Content = content;
            comment.UpdatedAt = DateTime.Now;
            _db.NotificationComments.Update(comment);
            _db.SaveChanges();

            TempData["Success"] = "Đã cập nhật bình luận!";
            return RedirectToAction("Details", new { id = comment.NotificationID });
        }

        // POST: Xóa bình luận
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteComment(int commentId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var comment = _db.NotificationComments.Find(commentId);
            if (comment == null)
            {
                TempData["Error"] = "Bình luận không tồn tại!";
                return RedirectToAction("Index");
            }

            var notification = _db.Notifications.Find(comment.NotificationID);

            // Chỉ cho phép người tạo comment hoặc giáo viên tạo thông báo xóa
            if (comment.UserID != userId.Value && notification?.TeacherID != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền xóa bình luận này!";
                return RedirectToAction("Details", new { id = comment.NotificationID });
            }

            _db.NotificationComments.Remove(comment);
            _db.SaveChanges();

            TempData["Success"] = "Đã xóa bình luận!";
            return RedirectToAction("Details", new { id = comment.NotificationID });
        }
    }
}
