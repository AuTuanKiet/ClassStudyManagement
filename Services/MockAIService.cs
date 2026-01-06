using OpenAI.Chat;

namespace ClassStudyManagement.Services
{
    public class MockAIService : IAIService
    {
        public Task<List<AssignmentSuggestion>> SuggestAssignmentsAsync(
            string subjectName, 
            string? subjectDescription = null, 
            int count = 5)
        {
            var suggestions = new List<AssignmentSuggestion>();
            for (int i = 1; i <= count; i++)
            {
                suggestions.Add(new AssignmentSuggestion
                {
                    Title = $"Bài tập {i}: {subjectName}",
                    Description = $"Đây là mô tả mẫu cho bài tập về {subjectName}. [MOCK DATA]",
                    Difficulty = i % 3 == 0 ? "Hard" : i % 2 == 0 ? "Medium" : "Easy",
                    EstimatedDays = i * 2
                });
            }
            return Task.FromResult(suggestions);
        }

        public Task<List<Question>> GenerateQuestionsAsync(
            string topic, 
            string difficulty, 
            int count = 10)
        {
            var questions = new List<Question>();
            for (int i = 1; i <= count; i++)
            {
                questions.Add(new Question
                {
                    QuestionText = $"Câu hỏi mẫu {i} về {topic}? [MOCK]",
                    Type = "MultipleChoice",
                    Options = new List<string> { "Đáp án A", "Đáp án B", "Đáp án C", "Đáp án D" },
                    CorrectAnswer = "Đáp án A",
                    Explanation = "Đây là giải thích mẫu [MOCK DATA]"
                });
            }
            return Task.FromResult(questions);
        }

        public Task<string> GenerateAssignmentDescriptionAsync(
            string title, 
            string subjectName, 
            string level = "intermediate")
        {
            var description = $@"📚 BÀI TẬP: {title.ToUpper()} [MOCK DATA]

🎯 MỤC TIÊU:
- Mục tiêu mẫu 1
- Mục tiêu mẫu 2

📝 YÊU CẦU:
- Yêu cầu mẫu 1
- Yêu cầu mẫu 2";

            return Task.FromResult(description);
        }

        public Task<GradingResult> GradeSubmissionAsync(
            string assignmentTitle, 
            string assignmentDescription, 
            string submissionContent, 
            double maxScore)
        {
            var result = new GradingResult
            {
                SuggestedScore = maxScore * 0.75,
                Feedback = "Đây là nhận xét mẫu từ Mock AI. [MOCK DATA]",
                Grade = "Tốt",
                OverallComment = "Bài làm ổn. [MOCK]",
                Criteria = new List<GradingCriterion>
                {
                    new GradingCriterion
                    {
                        Name = "Nội dung",
                        Score = maxScore * 0.3,
                        MaxScore = maxScore * 0.4,
                        Comment = "Nội dung khá tốt [MOCK]"
                    }
                },
                Strengths = new List<string> { "Điểm mạnh mẫu 1", "Điểm mạnh mẫu 2" },
                Improvements = new List<string> { "Cần cải thiện mẫu 1", "Cần cải thiện mẫu 2" }
            };
            return Task.FromResult(result);
        }

        public Task<PlagiarismResult> CheckPlagiarismAsync(
            string submissionContent, 
            List<string> otherSubmissions)
        {
            var result = new PlagiarismResult
            {
                SimilarityPercentage = 15.5,
                RiskLevel = "Low",
                Analysis = "Phân tích mẫu: Không phát hiện đạo văn. [MOCK DATA]",
                IsSuspicious = false,
                Recommendation = "Bài làm có vẻ tự làm. [MOCK]",
                Matches = new List<SimilarMatch>(),
                SuspiciousSections = new List<string>()
            };
            return Task.FromResult(result);
        }

        public Task<ChatbotResponse> ChatAsync(
            string question, 
            string? subject = null, 
            List<ChatMessage>? conversationHistory = null)
        {
            var response = new ChatbotResponse
            {
                Answer = $"Đây là câu trả lời mẫu cho câu hỏi: '{question}' [MOCK DATA]\n\nTrong môn {subject ?? "chung"}, bạn cần chú ý...",
                IsConfident = true,
                RelatedTopics = new List<string> { "Chủ đề liên quan 1", "Chủ đề liên quan 2" },
                SuggestedQuestions = new List<string> 
                { 
                    "Bạn có thể giải thích thêm không?",
                    "Cho tôi ví dụ khác được không?"
                },
                Explanation = "Giải thích bổ sung mẫu [MOCK]",
                Resources = new List<ResourceLink>()
            };
            return Task.FromResult(response);
        }
    }
}
