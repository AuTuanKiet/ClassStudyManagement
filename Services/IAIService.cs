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
}
