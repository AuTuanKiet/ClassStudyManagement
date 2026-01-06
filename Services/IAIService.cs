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

        /// <summary>
        /// AI tóm tắt tài liệu học tập
        /// </summary>
        Task<DocumentSummary> SummarizeDocumentAsync(string documentTitle, string documentContent, string summaryLevel = "medium");

        /// <summary>
        /// AI gợi ý lộ trình học tập cá nhân
        /// </summary>
        Task<LearningPathSuggestion> SuggestLearningPathAsync(
            string studentName,
            string subjectName,
            List<StudentPerformance> performances,
            string goal = "improve",
            int durationWeeks = 4);

        /// <summary>
        /// AI phân tích và tạo cảnh báo deadline thông minh
        /// </summary>
        Task<DeadlineAlertSuggestion> AnalyzeDeadlinesAsync(
            string studentName,
            List<DeadlineInfo> upcomingDeadlines,
            StudentWorkload workload);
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

    public class DocumentSummary
    {
        public string Title { get; set; } = string.Empty;
        public string ShortSummary { get; set; } = string.Empty;
        public List<KeyPoint> KeyPoints { get; set; } = new();
        public List<string> MainIdeas { get; set; } = new();
        public List<string> ImportantTerms { get; set; } = new();
        public string DetailedSummary { get; set; } = string.Empty;
        public List<StudyQuestion> SuggestedStudyQuestions { get; set; } = new();
        public string Conclusion { get; set; } = string.Empty;
        public int EstimatedReadingMinutes { get; set; }
    }

    public class KeyPoint
    {
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string Importance { get; set; } = "Medium"; // High, Medium, Low
    }

    public class StudyQuestion
    {
        public string Question { get; set; } = string.Empty;
        public string Purpose { get; set; } = string.Empty;
    }

    public class StudentProfile
    {
        public string StudentName { get; set; } = string.Empty;
        public List<SubjectPerformance> SubjectPerformances { get; set; } = new();
        public List<string> Interests { get; set; } = new();
        public string LearningStyle { get; set; } = string.Empty; // Visual, Auditory, Kinesthetic, Reading/Writing
        public string Goal { get; set; } = string.Empty;
        public int AvailableHoursPerWeek { get; set; }
        public List<string> WeakAreas { get; set; } = new();
        public List<string> StrongAreas { get; set; } = new();
    }

    public class SubjectPerformance
    {
        public string SubjectName { get; set; } = string.Empty;
        public double AverageScore { get; set; }
        public int CompletedAssignments { get; set; }
        public int TotalAssignments { get; set; }
        public string PerformanceLevel { get; set; } = string.Empty; // Excellent, Good, Average, NeedsImprovement
    }

    public class LearningPath
    {
        public string Title { get; set; } = string.Empty;
        public string Overview { get; set; } = string.Empty;
        public List<LearningPhase> Phases { get; set; } = new();
        public List<string> KeyRecommendations { get; set; } = new();
        public Dictionary<string, List<StudyResource>> RecommendedResources { get; set; } = new();
        public List<Milestone> Milestones { get; set; } = new();
        public string MotivationalMessage { get; set; } = string.Empty;
        public int EstimatedWeeks { get; set; }
    }

    public class LearningPhase
    {
        public string PhaseName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int DurationWeeks { get; set; }
        public List<LearningGoal> Goals { get; set; } = new();
        public List<StudyActivity> Activities { get; set; } = new();
        public string FocusArea { get; set; } = string.Empty;
    }

    public class LearningGoal
    {
        public string Goal { get; set; } = string.Empty;
        public string Measurable { get; set; } = string.Empty;
        public string Priority { get; set; } = "Medium"; // High, Medium, Low
    }

    public class StudyActivity
    {
        public string Activity { get; set; } = string.Empty;
        public int EstimatedHours { get; set; }
        public string Type { get; set; } = string.Empty; // Reading, Practice, Video, Discussion
        public string Difficulty { get; set; } = string.Empty;
    }

    public class StudyResource
    {
        public string Title { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // Video, Book, Website, Practice
        public string Description { get; set; } = string.Empty;
        public string Link { get; set; } = string.Empty;
    }

    public class Milestone
    {
        public string Title { get; set; } = string.Empty;
        public int Week { get; set; }
        public string Description { get; set; } = string.Empty;
        public List<string> SuccessCriteria { get; set; } = new();
    }

    public class LearningPathSuggestion
    {
        public string Title { get; set; } = string.Empty;
        public string Overview { get; set; } = string.Empty;
        public StudentAnalysis Analysis { get; set; } = new();
        public List<LearningWeek> Weeks { get; set; } = new();
        public List<string> StrengthAreas { get; set; } = new();
        public List<string> ImprovementAreas { get; set; } = new();
        public List<Milestone> Milestones { get; set; } = new();
        public List<string> RecommendedResources { get; set; } = new();
        public string Motivation { get; set; } = string.Empty;
    }

    public class StudentAnalysis
    {
        public double AverageScore { get; set; }
        public string CurrentLevel { get; set; } = string.Empty;
        public string LearningStyle { get; set; } = string.Empty;
        public List<string> TopicsMastered { get; set; } = new();
        public List<string> TopicsNeedImprovement { get; set; } = new();
    }

    public class LearningWeek
    {
        public int WeekNumber { get; set; }
        public string Theme { get; set; } = string.Empty;
        public List<string> Goals { get; set; } = new();
        public List<LearningActivity> Activities { get; set; } = new();
        public string Assessment { get; set; } = string.Empty;
    }

    public class LearningActivity
    {
        public string Type { get; set; } = string.Empty; // Study, Practice, Review, Project
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int EstimatedMinutes { get; set; }
        public string Difficulty { get; set; } = "Medium";
    }

    public class StudentPerformance
    {
        public string AssignmentTitle { get; set; } = string.Empty;
        public double Score { get; set; }
        public double MaxScore { get; set; }
        public string Topic { get; set; } = string.Empty;
        public DateTime CompletedDate { get; set; }
    }

    public class DeadlineAlertSuggestion
    {
        public string OverallStatus { get; set; } = string.Empty; // Critical, Busy, Manageable, Light
        public string AlertMessage { get; set; } = string.Empty;
        public List<PrioritizedDeadline> PrioritizedDeadlines { get; set; } = new();
        public List<string> Recommendations { get; set; } = new();
        public string TimeManagementAdvice { get; set; } = string.Empty;
        public bool NeedImmediateAction { get; set; }
    }

    public class DeadlineInfo
    {
        public int AssignmentID { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public double MaxScore { get; set; }
        public bool IsSubmitted { get; set; }
        public string Difficulty { get; set; } = "Medium";
    }

    public class StudentWorkload
    {
        public int TotalPendingAssignments { get; set; }
        public int AssignmentsDueTomorrow { get; set; }
        public int AssignmentsDueThisWeek { get; set; }
        public double AverageScore { get; set; }
        public int ConsecutiveLateSubmissions { get; set; }
    }

    public class PrioritizedDeadline
    {
        public int AssignmentID { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public string Priority { get; set; } = "Medium"; // Critical, High, Medium, Low
        public string Reason { get; set; } = string.Empty;
        public string SuggestedAction { get; set; } = string.Empty;
        public int EstimatedHoursNeeded { get; set; }
    }
}
