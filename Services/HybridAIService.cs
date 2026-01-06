using OpenAI.Chat;

namespace ClassStudyManagement.Services
{
    public class HybridAIService : IAIService
    {
        private readonly OpenAIService _openAIService;
        private readonly MockAIService _mockAIService;
        private readonly IConfiguration _configuration;

        public HybridAIService(IConfiguration configuration)
        {
            _configuration = configuration;
            _openAIService = new OpenAIService(configuration);
            _mockAIService = new MockAIService();
        }

        private bool UseRealAI()
        {
            var useReal = _configuration["AI:UseRealAPI"];
            return !string.IsNullOrEmpty(useReal) && bool.Parse(useReal);
        }

        public async Task<List<AssignmentSuggestion>> SuggestAssignmentsAsync(
            string subjectName, 
            string? subjectDescription = null, 
            int count = 5)
        {
            if (UseRealAI())
                return await _openAIService.SuggestAssignmentsAsync(subjectName, subjectDescription, count);
            else
                return await _mockAIService.SuggestAssignmentsAsync(subjectName, subjectDescription, count);
        }

        public async Task<List<Question>> GenerateQuestionsAsync(
            string topic, 
            string difficulty, 
            int count = 10)
        {
            if (UseRealAI())
                return await _openAIService.GenerateQuestionsAsync(topic, difficulty, count);
            else
                return await _mockAIService.GenerateQuestionsAsync(topic, difficulty, count);
        }

        public async Task<string> GenerateAssignmentDescriptionAsync(
            string title, 
            string subjectName, 
            string level = "intermediate")
        {
            if (UseRealAI())
                return await _openAIService.GenerateAssignmentDescriptionAsync(title, subjectName, level);
            else
                return await _mockAIService.GenerateAssignmentDescriptionAsync(title, subjectName, level);
        }

        public async Task<GradingResult> GradeSubmissionAsync(
            string assignmentTitle, 
            string assignmentDescription, 
            string submissionContent, 
            double maxScore)
        {
            if (UseRealAI())
                return await _openAIService.GradeSubmissionAsync(assignmentTitle, assignmentDescription, submissionContent, maxScore);
            else
                return await _mockAIService.GradeSubmissionAsync(assignmentTitle, assignmentDescription, submissionContent, maxScore);
        }

        public async Task<PlagiarismResult> CheckPlagiarismAsync(
            string submissionContent, 
            List<string> otherSubmissions)
        {
            if (UseRealAI())
                return await _openAIService.CheckPlagiarismAsync(submissionContent, otherSubmissions);
            else
                return await _mockAIService.CheckPlagiarismAsync(submissionContent, otherSubmissions);
        }

        public async Task<ChatbotResponse> ChatAsync(
            string question, 
            string? subject = null, 
            List<ChatMessage>? conversationHistory = null)
        {
            if (UseRealAI())
                return await _openAIService.ChatAsync(question, subject, conversationHistory);
            else
                return await _mockAIService.ChatAsync(question, subject, conversationHistory);
        }

        public async Task<DocumentSummary> SummarizeDocumentAsync(
            string documentTitle, 
            string documentContent, 
            string summaryLevel = "medium")
        {
            try
            {
                return await _openAIService.SummarizeDocumentAsync(documentTitle, documentContent, summaryLevel);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Hybrid] OpenAI failed, using Mock: {ex.Message}");
                return await _mockAIService.SummarizeDocumentAsync(documentTitle, documentContent, summaryLevel);
            }
        }

        public async Task<LearningPathSuggestion> SuggestLearningPathAsync(
            string studentName,
            string subjectName,
            List<StudentPerformance> performances,
            string goal = "improve",
            int durationWeeks = 4)
        {
            try
            {
                return await _openAIService.SuggestLearningPathAsync(studentName, subjectName, performances, goal, durationWeeks);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Hybrid] OpenAI failed, using Mock: {ex.Message}");
                return await _mockAIService.SuggestLearningPathAsync(studentName, subjectName, performances, goal, durationWeeks);
            }
        }

        public async Task<DeadlineAlertSuggestion> AnalyzeDeadlinesAsync(
            string studentName,
            List<DeadlineInfo> upcomingDeadlines,
            StudentWorkload workload)
        {
            try
            {
                return await _openAIService.AnalyzeDeadlinesAsync(studentName, upcomingDeadlines, workload);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Hybrid] OpenAI failed, using Mock: {ex.Message}");
                return await _mockAIService.AnalyzeDeadlinesAsync(studentName, upcomingDeadlines, workload);
            }
        }
    }
}
