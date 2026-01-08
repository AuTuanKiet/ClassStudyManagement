using ClassStudyManagement.Data;
using ClassStudyManagement.Models;
using Microsoft.AspNetCore.Mvc;

namespace ClassStudyManagement.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _db;
        public AccountController(ApplicationDbContext db)
        {
            _db = db;
        }

        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Login(string email, string password)
        {
            var user = _db.Users.FirstOrDefault(u => u.Email == email);

            if (user == null || user.PasswordHash != password)
            {
                ViewBag.Error = "Email hoặc mật khẩu không đúng!";
                return View();
            }

            HttpContext.Session.SetInt32("UserID", user.ID);
            HttpContext.Session.SetString("FullName", user.FullName);
            HttpContext.Session.SetString("Role", user.Role);

            return RedirectToAction("Index", "Home");
        }

        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Register(string fullname, string email, string password, string confirmPassword, string role)
        {
            // Validation
            if (string.IsNullOrEmpty(fullname) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(role))
            {
                ViewBag.Error = "Vui lòng điền đầy đủ thông tin.";
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp.";
                return View();
            }

            // Kiểm tra email đã tồn tại chưa
            if (_db.Users.Any(u => u.Email == email))
            {
                ViewBag.Error = "Email đã được sử dụng.";
                return View();
            }

            // Kiểm tra role hợp lệ
            if (role != "Teacher" && role != "Student" && role != "Admin")
            {
                ViewBag.Error = "Vai trò không hợp lệ.";
                return View();
            }

            // Tạo user mới
            var user = new User
            {
                FullName = fullname,
                Email = email,
                PasswordHash = password, // TODO: Sau này sẽ mã hóa bằng BCrypt
                Role = role,
                CreatedAt = DateTime.Now
            };

            _db.Users.Add(user);
            _db.SaveChanges();

            return RedirectToAction("Login");
        }

        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ForgotPassword(string email)
        {
            // Kiểm tra email có rỗng không
            if (string.IsNullOrEmpty(email))
            {
                ViewBag.Error = "Vui lòng nhập email.";
                return View();
            }

            // Kiểm tra email có tồn tại trong database không
            var user = _db.Users.FirstOrDefault(u => u.Email == email);

            if (user == null)
            {
                ViewBag.Error = "Email không tồn tại trong hệ thống.";
                return View();
            }

            // TODO: Sau này sẽ gửi email đặt lại mật khẩu qua SMTP
            // Hiện tại chỉ hiển thị thông báo thành công
            ViewBag.Success = $"Liên kết đặt lại mật khẩu đã được gửi đến email: {email}";
            ViewBag.UserName = user.FullName;

            return View();
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
