using ClassStudyManagement.Data;
using ClassStudyManagement.Models;
using ClassStudyManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpenAI.Chat;

namespace ClassStudyManagement.Controllers
{
    public class ChatbotController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IAIService _aiService;

        public ChatbotController(ApplicationDbContext db, IAIService aiService)
        {
            _db = db;
            _aiService = aiService;
        }

        // GET: Chatbot
        public IActionResult Index(int? subjectId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Lấy danh sách môn học của user
            var subjects = _db.Subjects
                .Where(s => s.TeacherID == userId.Value)
                .ToList();

            if (HttpContext.Session.GetString("Role") == "Student")
            {
                var studentClassIds = _db.ClassMembers
                    .Where(cm => cm.UserID == userId.Value)
                    .Select(cm => cm.ClassID)
                    .ToList();

                var classSubjectIds = _db.ClassSubjects
                    .Where(cs => studentClassIds.Contains(cs.ClassID))
                    .Select(cs => cs.SubjectID)
                    .Distinct()
                    .ToList();

                subjects = _db.Subjects
                    .Where(s => classSubjectIds.Contains(s.SubjectID))
                    .ToList();
            }

            ViewBag.Subjects = subjects;
            ViewBag.SelectedSubjectId = subjectId;

            // Lấy lịch sử chat gần đây (20 tin nhắn cuối)
            var chatHistory = _db.ChatHistories
                .Where(ch => ch.UserID == userId.Value)
                .OrderByDescending(ch => ch.CreatedAt)
                .Take(20)
                .OrderBy(ch => ch.CreatedAt)
                .ToList();

            return View(chatHistory);
        }

        // POST: Send Message
        [HttpPost]
        public async Task<IActionResult> SendMessage(string message, int? subjectId)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập!" });
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                return Json(new { success = false, message = "Tin nhắn không được để trống!" });
            }

            try
            {
                // Lưu câu hỏi của user
                var userChat = new ChatHistory
                {
                    UserID = userId.Value,
                    SubjectID = subjectId,
                    Role = "User",
                    Message = message,
                    CreatedAt = DateTime.Now
                };
                _db.ChatHistories.Add(userChat);
                await _db.SaveChangesAsync();

                // Lấy lịch sử chat để context - FIX: Explicitly cast to List<ChatMessage>
                var conversationHistory = _db.ChatHistories
                    .Where(ch => ch.UserID == userId.Value)
                    .OrderByDescending(ch => ch.CreatedAt)
                    .Take(10)
                    .OrderBy(ch => ch.CreatedAt)
                    .AsEnumerable() // Execute query first
                    .Select(ch => ch.Role == "User" 
                        ? (ChatMessage)new UserChatMessage(ch.Message)
                        : (ChatMessage)new AssistantChatMessage(ch.Message))
                    .ToList();

                // Lấy tên môn học nếu có
                string? subjectName = null;
                if (subjectId.HasValue)
                {
                    subjectName = _db.Subjects.Find(subjectId.Value)?.SubjectName;
                }

                // Gọi AI - conversationHistory đã là List<ChatMessage>
                var response = await _aiService.ChatAsync(message, subjectName, conversationHistory);

                // Lưu câu trả lời của AI
                var assistantChat = new ChatHistory
                {
                    UserID = userId.Value,
                    SubjectID = subjectId,
                    Role = "Assistant",
                    Message = response.Answer,
                    CreatedAt = DateTime.Now
                };
                _db.ChatHistories.Add(assistantChat);
                await _db.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    response = new
                    {
                        answer = response.Answer,
                        relatedTopics = response.RelatedTopics,
                        suggestedQuestions = response.SuggestedQuestions,
                        resources = response.Resources,
                        explanation = response.Explanation,
                        isConfident = response.IsConfident,
                        userChatId = userChat.ChatID,
                        assistantChatId = assistantChat.ChatID,
                        timestamp = assistantChat.CreatedAt.ToString("HH:mm")
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi khi gửi tin nhắn: " + ex.Message
                });
            }
        }

        // POST: Clear History
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ClearHistory()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var userChats = _db.ChatHistories.Where(ch => ch.UserID == userId.Value);
            _db.ChatHistories.RemoveRange(userChats);
            _db.SaveChanges();

            TempData["Success"] = "Đã xóa lịch sử trò chuyện!";
            return RedirectToAction("Index");
        }

        // GET: Export Chat History
        public IActionResult ExportHistory()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var chatHistory = _db.ChatHistories
                .Include(ch => ch.Subject)
                .Where(ch => ch.UserID == userId.Value)
                .OrderBy(ch => ch.CreatedAt)
                .ToList();

            var text = "=== LỊCH SỬ TRÒ CHUYỆN VỚI AI ===\n\n";
            foreach (var chat in chatHistory)
            {
                text += $"[{chat.CreatedAt:dd/MM/yyyy HH:mm}] {chat.Role}";
                if (chat.Subject != null)
                    text += $" ({chat.Subject.SubjectName})";
                text += $":\n{chat.Message}\n\n";
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(text);
            return File(bytes, "text/plain", $"chat_history_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
        }
    }
}