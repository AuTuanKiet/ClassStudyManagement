using OpenAI.Chat;

namespace ClassStudyManagement.Services
{
    public class MonitoredAIService : IAIService
    {
        private readonly IAIService _innerService;
        private static int _requestCount = 0;
        private static DateTime _lastResetTime = DateTime.UtcNow;
        private static readonly object _lock = new object();
        private const int MAX_REQUESTS_PER_HOUR = 100;

        public MonitoredAIService(IAIService innerService)
        {
            _innerService = innerService;
        }

        private void CheckAndIncrementRequestCount()
        {
            lock (_lock)
            {
                // Reset counter nếu đã qua 1 giờ
                if (DateTime.UtcNow - _lastResetTime > TimeSpan.FromHours(1))
                {
                    _requestCount = 0;
                    _lastResetTime = DateTime.UtcNow;
                }

                // Kiểm tra giới hạn
                if (_requestCount >= MAX_REQUESTS_PER_HOUR)
                {
                    throw new Exception($"Đã đạt giới hạn {MAX_REQUESTS_PER_HOUR} request AI trong giờ này! Vui lòng thử lại sau.");
                }

                _requestCount++;
                Console.WriteLine($"[AI Monitor] Request #{_requestCount}/{MAX_REQUESTS_PER_HOUR} at {DateTime.UtcNow:HH:mm:ss}");
            }
        }

        public async Task<List<AssignmentSuggestion>> SuggestAssignmentsAsync(
            string subjectName, 
            string? subjectDescription = null, 
            int count = 5)
        {
            CheckAndIncrementRequestCount();
            return await _innerService.SuggestAssignmentsAsync(subjectName, subjectDescription, count);
        }

        public async Task<List<Question>> GenerateQuestionsAsync(
            string topic, 
            string difficulty, 
            int count = 10)
        {
            CheckAndIncrementRequestCount();
            return await _innerService.GenerateQuestionsAsync(topic, difficulty, count);
        }

        public async Task<string> GenerateAssignmentDescriptionAsync(
            string title, 
            string subjectName, 
            string level = "intermediate")
        {
            CheckAndIncrementRequestCount();
            return await _innerService.GenerateAssignmentDescriptionAsync(title, subjectName, level);
        }

        public async Task<GradingResult> GradeSubmissionAsync(
            string assignmentTitle, 
            string assignmentDescription, 
            string submissionContent, 
            double maxScore)
        {
            CheckAndIncrementRequestCount();
            return await _innerService.GradeSubmissionAsync(assignmentTitle, assignmentDescription, submissionContent, maxScore);
        }

        public async Task<PlagiarismResult> CheckPlagiarismAsync(
            string submissionContent, 
            List<string> otherSubmissions)
        {
            CheckAndIncrementRequestCount();
            return await _innerService.CheckPlagiarismAsync(submissionContent, otherSubmissions);
        }

        public async Task<ChatbotResponse> ChatAsync(
            string question, 
            string? subject = null, 
            List<ChatMessage>? conversationHistory = null)
        {
            CheckAndIncrementRequestCount();
            return await _innerService.ChatAsync(question, subject, conversationHistory);
        }

        // Method để xem thống kê (optional - có thể gọi từ admin panel)
        public static (int CurrentCount, int MaxCount, DateTime LastReset) GetStatistics()
        {
            lock (_lock)
            {
                return (_requestCount, MAX_REQUESTS_PER_HOUR, _lastResetTime);
            }
        }

        // Method để reset counter thủ công (optional)
        public static void ResetCounter()
        {
            lock (_lock)
            {
                _requestCount = 0;
                _lastResetTime = DateTime.UtcNow;
                Console.WriteLine($"[AI Monitor] Counter reset at {DateTime.UtcNow:HH:mm:ss}");
            }
        }
    }
}