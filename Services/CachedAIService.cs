using Microsoft.Extensions.Caching.Memory;
using OpenAI.Chat;

namespace ClassStudyManagement.Services
{
    public class CachedAIService : IAIService
    {
        private readonly IAIService _innerService;
        private readonly IMemoryCache _cache;
        private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(30);

        public CachedAIService(IAIService innerService, IMemoryCache cache)
        {
            _innerService = innerService;
            _cache = cache;
        }

        public async Task<List<AssignmentSuggestion>> SuggestAssignmentsAsync(
            string subjectName, 
            string? subjectDescription = null, 
            int count = 5)
        {
            var cacheKey = $"suggest_{subjectName}_{subjectDescription}_{count}";
            return await _cache.GetOrCreateAsync(cacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = _cacheExpiration;
                return await _innerService.SuggestAssignmentsAsync(subjectName, subjectDescription, count);
            });
        }

        public async Task<List<Question>> GenerateQuestionsAsync(
            string topic, 
            string difficulty, 
            int count = 10)
        {
            var cacheKey = $"questions_{topic}_{difficulty}_{count}";
            return await _cache.GetOrCreateAsync(cacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = _cacheExpiration;
                return await _innerService.GenerateQuestionsAsync(topic, difficulty, count);
            });
        }

        public async Task<string> GenerateAssignmentDescriptionAsync(
            string title, 
            string subjectName, 
            string level = "intermediate")
        {
            var cacheKey = $"description_{title}_{subjectName}_{level}";
            return await _cache.GetOrCreateAsync(cacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = _cacheExpiration;
                return await _innerService.GenerateAssignmentDescriptionAsync(title, subjectName, level);
            });
        }

        // Không cache grading - luôn mới
        public async Task<GradingResult> GradeSubmissionAsync(
            string assignmentTitle, 
            string assignmentDescription, 
            string submissionContent, 
            double maxScore)
        {
            return await _innerService.GradeSubmissionAsync(assignmentTitle, assignmentDescription, submissionContent, maxScore);
        }

        // Không cache plagiarism - luôn mới
        public async Task<PlagiarismResult> CheckPlagiarismAsync(
            string submissionContent, 
            List<string> otherSubmissions)
        {
            return await _innerService.CheckPlagiarismAsync(submissionContent, otherSubmissions);
        }

        // Không cache chat - cần context mới
        public async Task<ChatbotResponse> ChatAsync(
            string question, 
            string? subject = null, 
            List<ChatMessage>? conversationHistory = null)
        {
            return await _innerService.ChatAsync(question, subject, conversationHistory);
        }
    }
}
