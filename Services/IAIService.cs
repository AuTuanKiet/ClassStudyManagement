using OpenAI.Chat;

namespace ClassStudyManagement.Services
{
    public interface IAIService
    {
        /// <summary>
        /// Gợi ý bài tập dựa trên môn học
        /// </summary>
        Task<List<AssignmentSuggestion>> SuggestAssignmentsAsync(string subjectName, string? subjectDescription = null, int count = 5);

        /// <summary>
        /// Tạo câu hỏi cho bài tập
        /// </summary>
        Task<List<Question>> GenerateQuestionsAsync(string topic, string difficulty, int count = 10);

        /// <summary>
        /// Tạo nội dung bài tập chi tiết
        /// </summary>
        Task<string> GenerateAssignmentDescriptionAsync(string title, string subjectName, string level = "intermediate");

        /// <summary>
        /// AI chấm bài và đề xuất điểm
        /// </summary>
        Task<GradingResult> GradeSubmissionAsync(string assignmentTitle, string assignmentDescription, string submissionContent, double maxScore);

        /// <summary>
        /// AI kiểm tra đạo văn
        /// </summary>
        Task<PlagiarismResult> CheckPlagiarismAsync(string submissionContent, List<string> otherSubmissions);

        /// <summary>
        /// Chatbot AI trả lời câu hỏi học tập
        /// </summary>
        Task<ChatbotResponse> ChatAsync(string question, string? subject = null, List<ChatMessage>? conversationHistory = null);
    }

    public class AssignmentSuggestion
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Difficulty { get; set; } = "Medium"; // Easy, Medium, Hard
        public int EstimatedDays { get; set; } = 7;
    }

    public class Question
    {
        public string QuestionText { get; set; } = string.Empty;
        public string Type { get; set; } = "MultipleChoice"; // MultipleChoice, TrueFalse, ShortAnswer, Essay
        public List<string> Options { get; set; } = new();
        public string CorrectAnswer { get; set; } = string.Empty;
        public string Explanation { get; set; } = string.Empty;
    }

    public class GradingResult
    {
        public double SuggestedScore { get; set; }
        public string Feedback { get; set; } = string.Empty;
        public List<GradingCriterion> Criteria { get; set; } = new();
        public string OverallComment { get; set; } = string.Empty;
        public List<string> Strengths { get; set; } = new();
        public List<string> Improvements { get; set; } = new();
        public string Grade { get; set; } = string.Empty; // Xuất sắc, Tốt, Trung bình, Yếu
    }

    public class GradingCriterion
    {
        public string Name { get; set; } = string.Empty;
        public double Score { get; set; }
        public double MaxScore { get; set; }
        public string Comment { get; set; } = string.Empty;
    }

    public class PlagiarismResult
    {
        public double SimilarityPercentage { get; set; }
        public string RiskLevel { get; set; } = string.Empty; // Low, Medium, High, Very High
        public List<SimilarMatch> Matches { get; set; } = new();
        public string Analysis { get; set; } = string.Empty;
        public List<string> SuspiciousSections { get; set; } = new();
        public bool IsSuspicious { get; set; }
        public string Recommendation { get; set; } = string.Empty;
    }

    public class SimilarMatch
    {
        public int SubmissionIndex { get; set; }
        public double SimilarityScore { get; set; }
        public List<string> CommonPhrases { get; set; } = new();
        public string Description { get; set; } = string.Empty;
    }

    public class ChatbotResponse
    {
        public string Answer { get; set; } = string.Empty;
        public List<string> RelatedTopics { get; set; } = new();
        public List<string> SuggestedQuestions { get; set; } = new();
        public List<ResourceLink> Resources { get; set; } = new();
        public string Explanation { get; set; } = string.Empty;
        public bool IsConfident { get; set; } = true;
    }

    public class ResourceLink
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // Video, Article, Exercise
    }

    public class ChatHistoryMessage
    {
        public string Role { get; set; } = string.Empty; // User, Assistant
        public string Content { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}
