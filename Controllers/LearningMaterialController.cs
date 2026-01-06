using ClassStudyManagement.Data;
using ClassStudyManagement.Models;
using ClassStudyManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ClassStudyManagement.Controllers
{
    public class LearningMaterialController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IAIService _aiService;

        public LearningMaterialController(ApplicationDbContext db, IWebHostEnvironment webHostEnvironment, IAIService aiService)
        {
            _db = db;
            _webHostEnvironment = webHostEnvironment;
            _aiService = aiService;
        }

        // GET: Danh sách tài liệu
        public IActionResult Index(int? classId, int? subjectId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            string? role = HttpContext.Session.GetString("Role");
            IQueryable<LearningMaterial> query = _db.LearningMaterials
                .Include(lm => lm.Subject)
                .Include(lm => lm.Class)
                .Include(lm => lm.Uploader);

            if (role == "Teacher")
            {
                // Giáo viên xem tài liệu của lớp mình dạy
                query = query.Where(lm => lm.Uploader.ID == userId.Value);
            }
            else if (role == "Student")
            {
                // Học sinh xem tài liệu của lớp mình tham gia
                var studentClassIds = _db.ClassMembers
                    .Where(cm => cm.UserID == userId.Value)
                    .Select(cm => cm.ClassID)
                    .ToList();

                query = query.Where(lm => studentClassIds.Contains(lm.ClassID));
            }

            // Lọc theo lớp
            if (classId.HasValue)
            {
                query = query.Where(lm => lm.ClassID == classId.Value);
                ViewBag.FilteredClass = _db.Classes.Find(classId.Value);
            }

            // Lọc theo môn học
            if (subjectId.HasValue)
            {
                query = query.Where(lm => lm.SubjectID == subjectId.Value);
                ViewBag.FilteredSubject = _db.Subjects.Find(subjectId.Value);
            }

            var materials = query.OrderByDescending(lm => lm.UploadedAt).ToList();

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

            return View(materials);
        }

        // GET: Upload tài liệu (chỉ Teacher)
        [HttpGet]
        public IActionResult Upload()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể upload tài liệu!";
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

        // POST: Upload tài liệu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(LearningMaterial material, IFormFile file)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            string? role = HttpContext.Session.GetString("Role");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (role != "Teacher")
            {
                TempData["Error"] = "Chỉ giáo viên mới có thể upload tài liệu!";
                return RedirectToAction("Index");
            }

            // Xóa validation errors cho các navigation properties
            ModelState.Remove("Subject");
            ModelState.Remove("Class");
            ModelState.Remove("Uploader");
            ModelState.Remove("FilePath");

            // Kiểm tra file
            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("", "Vui lòng chọn file để upload!");
            }
            else
            {
                // Kiểm tra kích thước file (tối đa 50MB)
                if (file.Length > 50 * 1024 * 1024)
                {
                    ModelState.AddModelError("", "Kích thước file không được vượt quá 50MB!");
                }

                // Kiểm tra loại file
                var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".zip", ".rar", ".jpg", ".jpeg", ".png", ".mp4", ".txt" };
                var fileExtension = Path.GetExtension(file.FileName).ToLower();
                if (!allowedExtensions.Contains(fileExtension))
                {
                    ModelState.AddModelError("", "Loại file không được hỗ trợ! Chỉ chấp nhận: " + string.Join(", ", allowedExtensions));
                }
            }

            if (ModelState.IsValid && file != null)
            {
                // Kiểm tra teacher có quyền với môn học và lớp không
                var subject = _db.Subjects.Find(material.SubjectID);
                var classroom = _db.Classes.Find(material.ClassID);

                if (subject == null || classroom == null)
                {
                    TempData["Error"] = "Môn học hoặc lớp học không tồn tại!";
                    LoadViewBagData(userId.Value, material);
                    return View(material);
                }

                if (subject.TeacherID != userId.Value || classroom.TeacherID != userId.Value)
                {
                    TempData["Error"] = "Bạn không có quyền upload tài liệu cho môn học hoặc lớp này!";
                    LoadViewBagData(userId.Value, material);
                    return View(material);
                }

                try
                {
                    // Tạo thư mục lưu trữ nếu chưa có
                    var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "materials");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    // Tạo tên file unique
                    var uniqueFileName = $"{Guid.NewGuid()}_{file.FileName}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    // Lưu file
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(fileStream);
                    }

                    // Lưu đường dẫn relative vào database
                    material.FilePath = $"/uploads/materials/{uniqueFileName}";
                    material.UploadedBy = userId.Value;
                    material.UploadedAt = DateTime.Now;

                    _db.LearningMaterials.Add(material);
                    _db.SaveChanges();

                    TempData["Success"] = "Upload tài liệu thành công!";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Lỗi khi upload file: " + ex.Message;
                }
            }

            // Nếu có lỗi, load lại dropdowns
            LoadViewBagData(userId.Value, material);
            return View(material);
        }

        // GET: Chi tiết tài liệu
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

            var material = _db.LearningMaterials
                .Include(lm => lm.Subject)
                .Include(lm => lm.Class)
                .Include(lm => lm.Uploader)
                .FirstOrDefault(lm => lm.MaterialID == id);

            if (material == null)
            {
                return NotFound();
            }

            return View(material);
        }

        // GET: Download tài liệu
        [HttpGet]
        public IActionResult Download(int? id)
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

            var material = _db.LearningMaterials.Find(id);
            if (material == null)
            {
                return NotFound();
            }

            var filePath = Path.Combine(_webHostEnvironment.WebRootPath, material.FilePath.TrimStart('/'));

            if (!System.IO.File.Exists(filePath))
            {
                TempData["Error"] = "File không tồn tại!";
                return RedirectToAction("Details", new { id = id });
            }

            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            var fileName = Path.GetFileName(material.FilePath);

            return File(fileBytes, "application/octet-stream", fileName);
        }

        // POST: Xóa tài liệu (chỉ Teacher)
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
                TempData["Error"] = "Chỉ giáo viên mới có thể xóa tài liệu!";
                return RedirectToAction("Index");
            }

            var material = _db.LearningMaterials.Find(id);

            if (material == null)
            {
                TempData["Error"] = "Tài liệu không tồn tại!";
                return RedirectToAction("Index");
            }

            if (material.UploadedBy != userId.Value)
            {
                TempData["Error"] = "Bạn không có quyền xóa tài liệu này!";
                return RedirectToAction("Index");
            }

            try
            {
                // Xóa file vật lý
                var filePath = Path.Combine(_webHostEnvironment.WebRootPath, material.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                // Xóa record trong database
                _db.LearningMaterials.Remove(material);
                _db.SaveChanges();

                TempData["Success"] = "Xóa tài liệu thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi xóa tài liệu: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // GET: Summarize Document
        [HttpGet]
        public IActionResult Summarize(int? id)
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

            var material = _db.LearningMaterials
                .Include(lm => lm.Subject)
                .Include(lm => lm.Class)
                .Include(lm => lm.Uploader)
                .FirstOrDefault(lm => lm.MaterialID == id);

            if (material == null)
            {
                return NotFound();
            }

            // Kiểm tra quyền truy cập
            var role = HttpContext.Session.GetString("Role");
            if (role == "Teacher" && material.UploadedBy != userId.Value)
            {
                var isTeacherOfClass = _db.Classes.Any(c => c.ID == material.ClassID && c.TeacherID == userId.Value);
                if (!isTeacherOfClass)
                {
                    TempData["Error"] = "Bạn không có quyền truy cập tài liệu này!";
                    return RedirectToAction("Index");
                }
            }
            else if (role == "Student")
            {
                var isStudentInClass = _db.ClassMembers.Any(cm => cm.UserID == userId.Value && cm.ClassID == material.ClassID);
                if (!isStudentInClass)
                {
                    TempData["Error"] = "Bạn không có quyền truy cập tài liệu này!";
                    return RedirectToAction("Index");
                }
            }

            return View(material);
        }

        // POST: Get AI Summary
        [HttpPost]
        public async Task<IActionResult> GetSummary(int materialId, string summaryLevel = "medium")
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập!" });
            }

            var material = _db.LearningMaterials
                .Include(lm => lm.Subject)
                .Include(lm => lm.Class)
                .FirstOrDefault(lm => lm.MaterialID == materialId);

            if (material == null)
            {
                return Json(new { success = false, message = "Không tìm thấy tài liệu!" });
            }

            try
            {
                // Đọc nội dung file (chỉ support text-based files)
                var filePath = Path.Combine(_webHostEnvironment.WebRootPath, material.FilePath.TrimStart('/'));
                
                string fileContent = "";
                var extension = Path.GetExtension(filePath).ToLower();

                if (extension == ".txt")
                {
                    fileContent = await System.IO.File.ReadAllTextAsync(filePath);
                }
                else
                {
                    // Sử dụng Description làm nội dung nếu không phải text file
                    fileContent = material.Description ?? material.Title;
                }

                // Giới hạn độ dài content (tránh vượt quá token limit)
                if (fileContent.Length > 10000)
                {
                    fileContent = fileContent.Substring(0, 10000) + "... (nội dung đã được rút gọn)";
                }

                // Gọi AI
                var summary = await _aiService.SummarizeDocumentAsync(
                    material.Title,
                    fileContent,
                    summaryLevel
                );

                return Json(new
                {
                    success = true,
                    summary = summary
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi khi tạo tóm tắt: " + ex.Message
                });
            }
        }

        // Helper method
        private void LoadViewBagData(int teacherId, LearningMaterial? material = null)
        {
            ViewBag.Subjects = new SelectList(
                _db.Subjects.Where(s => s.TeacherID == teacherId).ToList(),
                "SubjectID",
                "SubjectName",
                material?.SubjectID
            );

            ViewBag.Classes = new SelectList(
                _db.Classes.Where(c => c.TeacherID == teacherId).ToList(),
                "ID",
                "ClassName",
                material?.ClassID
            );
        }
    }
}