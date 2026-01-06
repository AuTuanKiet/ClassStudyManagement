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
    }
}
