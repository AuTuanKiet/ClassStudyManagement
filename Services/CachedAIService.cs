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

        public async Task<GradingResult> GradeSubmissionAsync(
            string assignmentTitle, 
            string assignmentDescription, 
            string submissionContent, 
            double maxScore)
        {
            return await _innerService.GradeSubmissionAsync(assignmentTitle, assignmentDescription, submissionContent, maxScore);
        }

        public async Task<PlagiarismResult> CheckPlagiarismAsync(
            string submissionContent, 
            List<string> otherSubmissions)
        {
            return await _innerService.CheckPlagiarismAsync(submissionContent, otherSubmissions);
        }

        public async Task<ChatbotResponse> ChatAsync(
            string question, 
            string? subject = null, 
            List<ChatMessage>? conversationHistory = null)
        {
            return await _innerService.ChatAsync(question, subject, conversationHistory);
        }

        public async Task<DocumentSummary> SummarizeDocumentAsync(string documentTitle, string documentContent, string summaryLevel = "medium")
        {
            var contentHash = documentContent.GetHashCode().ToString();
            var cacheKey = $"summary_{documentTitle}_{contentHash}_{summaryLevel}";
            
            if (_cache.TryGetValue(cacheKey, out DocumentSummary? cachedResult))
            {
                Console.WriteLine($"[Cache HIT] {cacheKey}");
                return cachedResult!;
            }

            Console.WriteLine($"[Cache MISS] {cacheKey}");
            var result = await _innerService.SummarizeDocumentAsync(documentTitle, documentContent, summaryLevel);
            _cache.Set(cacheKey, result, TimeSpan.FromDays(7));
            return result;
        }

        public async Task<LearningPathSuggestion> SuggestLearningPathAsync(
            string studentName,
            string subjectName,
            List<StudentPerformance> performances,
            string goal = "improve",
            int durationWeeks = 4)
        {
            var perfHash = string.Join(",", performances.Select(p => $"{p.Score}/{p.MaxScore}")).GetHashCode();
            var cacheKey = $"learningpath_{studentName}_{subjectName}_{goal}_{durationWeeks}_{perfHash}";

            if (_cache.TryGetValue(cacheKey, out LearningPathSuggestion? cachedResult))
            {
                Console.WriteLine($"[Cache HIT] {cacheKey}");
                return cachedResult!;
            }

            Console.WriteLine($"[Cache MISS] {cacheKey}");
            var result = await _innerService.SuggestLearningPathAsync(studentName, subjectName, performances, goal, durationWeeks);
            _cache.Set(cacheKey, result, TimeSpan.FromDays(7));
            return result;
        }

        public async Task<DeadlineAlertSuggestion> AnalyzeDeadlinesAsync(
            string studentName,
            List<DeadlineInfo> upcomingDeadlines,
            StudentWorkload workload)
        {
            return await _innerService.AnalyzeDeadlinesAsync(studentName, upcomingDeadlines, workload);
        }
    }
}
