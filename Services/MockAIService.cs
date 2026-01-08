using OpenAI.Chat;
using System.Linq;

namespace ClassStudyManagement.Services
{
    public class MockAIService : IAIService
    {
        public Task<List<AssignmentSuggestion>> SuggestAssignmentsAsync(
            string subjectName, 
            string? subjectDescription = null, 
            int count = 5)
        {
            // Tạo gợi ý dựa trên môn học
            var suggestions = GenerateSubjectSpecificSuggestions(subjectName, count);
            return Task.FromResult(suggestions);
        }

        private List<AssignmentSuggestion> GenerateSubjectSpecificSuggestions(string subjectName, int count)
        {
            var suggestions = new List<AssignmentSuggestion>();
            var lowerSubject = subjectName.ToLower();

            if (lowerSubject.Contains("toán") || lowerSubject.Contains("math"))
            {
                suggestions.Add(new AssignmentSuggestion
                {
                    Title = "Giải phương trình bậc hai",
                    Description = @"🎯 MỤC TIÊU:
- Nắm vững công thức giải phương trình bậc hai
- Phân biệt các trường hợp delta dương, âm, bằng 0
- Vận dụng vào bài toán thực tế

📝 YÊU CẦU:
- Giải 10 phương trình bậc hai với các hệ số khác nhau
- Vẽ đồ thị parabol tương ứng
- Trình bày chi tiết các bước giải

💡 HƯỚNG DẪN:
1. Xác định hệ số a, b, c
2. Tính delta = b² - 4ac
3. Áp dụng công thức nghiệm
4. Kiểm tra lại đáp án

⚠️ [MOCK DATA - Vui lòng cấu hình OpenAI API để nhận gợi ý thực tế]",
                    Difficulty = "Medium",
                    EstimatedDays = 5
                });
                
                suggestions.Add(new AssignmentSuggestion
                {
                    Title = "Bài tập về hình học không gian",
                    Description = @"🎯 MỤC TIÊU:
- Hiểu và vận dụng công thức tính thể tích, diện tích
- Rèn luyện tư duy không gian
- Giải quyết bài toán thực tế

📝 YÊU CẦU:
- Tính thể tích, diện tích của 5 hình không gian
- Vẽ hình minh họa
- Giải thích cách làm

⚠️ [MOCK DATA]",
                    Difficulty = "Hard",
                    EstimatedDays = 7
                });
            }
            else if (lowerSubject.Contains("anh") || lowerSubject.Contains("english"))
            {
                suggestions.Add(new AssignmentSuggestion
                {
                    Title = "Write an essay about environmental protection",
                    Description = @"🎯 OBJECTIVES:
- Practice essay writing skills
- Expand vocabulary on environmental topics
- Develop critical thinking

📝 REQUIREMENTS:
- Write a 250-300 word essay
- Use at least 5 linking words
- Include introduction, body, and conclusion
- Proofread for grammar and spelling

💡 TIPS:
- Research current environmental issues
- Use examples to support your points
- Check grammar and vocabulary

⚠️ [MOCK DATA - Please configure OpenAI API for real suggestions]",
                    Difficulty = "Medium",
                    EstimatedDays = 4
                });
                
                suggestions.Add(new AssignmentSuggestion
                {
                    Title = "Present about your favorite book",
                    Description = @"🎯 OBJECTIVES:
- Practice speaking skills
- Improve presentation techniques
- Build confidence in English

📝 REQUIREMENTS:
- Prepare a 5-minute presentation
- Include slides or visual aids
- Answer questions from classmates
- Record your presentation

⚠️ [MOCK DATA]",
                    Difficulty = "Easy",
                    EstimatedDays = 3
                });
            }
            else if (lowerSubject.Contains("văn") || lowerSubject.Contains("literature"))
            {
                suggestions.Add(new AssignmentSuggestion
                {
                    Title = "Phân tích bài thơ Việt Bắc - Tố Hữu",
                    Description = @"🎯 MỤC TIÊU:
- Hiểu nội dung và nghệ thuật bài thơ
- Rèn luyện kỹ năng phân tích văn học
- Nắm được phong cách thơ ca cách mạng

📝 YÊU CẦU:
- Phân tích 3-4 đoạn thơ tiêu biểu
- Nêu chủ đề và thông điệp
- Phân tích biện pháp nghệ thuật
- Viết bài 800-1000 từ

💡 HƯỚNG DẪN:
- Đọc kỹ tác phẩm nhiều lần
- Tra cứu tư liệu về hoàn cảnh sáng tác
- Liên hệ thực tế

⚠️ [MOCK DATA]",
                    Difficulty = "Medium",
                    EstimatedDays = 6
                });
            }
            else if (lowerSubject.Contains("lý") || lowerSubject.Contains("physics"))
            {
                suggestions.Add(new AssignmentSuggestion
                {
                    Title = "Thí nghiệm định luật Ôm",
                    Description = @"🎯 MỤC TIÊU:
- Kiểm chứng định luật Ôm trong thực tế
- Rèn luyện kỹ năng thí nghiệm
- Phân tích và xử lý số liệu

📝 YÊU CẦU:
- Thiết lập mạch điện theo sơ đồ
- Đo và ghi nhận số liệu
- Vẽ đồ thị U-I
- Viết báo cáo thí nghiệm

⚠️ [MOCK DATA]",
                    Difficulty = "Medium",
                    EstimatedDays = 5
                });
            }
            else if (lowerSubject.Contains("hóa") || lowerSubject.Contains("chemistry"))
            {
                suggestions.Add(new AssignmentSuggestion
                {
                    Title = "Cân bằng phương trình hóa học",
                    Description = @"🎯 MỤC TIÊU:
- Nắm vững nguyên tắc bảo toàn khối lượng
- Thành thạo kỹ năng cân bằng phương trình
- Vận dụng vào bài tập tính toán

📝 YÊU CẦU:
- Cân bằng 20 phương trình hóa học
- Giải thích nguyên tắc cân bằng
- Tính toán theo phương trình

⚠️ [MOCK DATA]",
                    Difficulty = "Easy",
                    EstimatedDays = 4
                });
            }
            else
            {
                // Generic suggestions for other subjects
                for (int i = 1; i <= Math.Min(count, 3); i++)
                {
                    suggestions.Add(new AssignmentSuggestion
                    {
                        Title = $"Bài tập {i}: {subjectName}",
                        Description = $@"🎯 MỤC TIÊU:
- Củng cố kiến thức về {subjectName}
- Phát triển kỹ năng tư duy và giải quyết vấn đề
- Vận dụng lý thuyết vào thực tế

📝 YÊU CẦU:
- Hoàn thành đầy đủ các bài tập
- Trình bày rõ ràng, logic
- Giải thích cách làm chi tiết

💡 HƯỚNG DẪN:
- Ôn lại lý thuyết liên quan
- Tham khảo tài liệu học tập
- Làm việc nhóm để trao đổi

⚠️ [MOCK DATA - Vui lòng cấu hình OpenAI API để nhận gợi ý thực tế từ AI]",
                        Difficulty = i % 3 == 0 ? "Hard" : i % 2 == 0 ? "Medium" : "Easy",
                        EstimatedDays = 3 + i * 2
                    });
                }
            }

            // Fill up to count if needed
            while (suggestions.Count < count)
            {
                var remaining = count - suggestions.Count;
                suggestions.Add(new AssignmentSuggestion
                {
                    Title = $"Bài tập mở rộng {remaining}: {subjectName}",
                    Description = $@"🎯 MỤC TIÊU:
- Mở rộng kiến thức về {subjectName}
- Phát triển tư duy sáng tạo

📝 YÊU CẦU:
- Nghiên cứu chủ đề theo hướng dẫn
- Trình bày kết quả

⚠️ [MOCK DATA - Để nhận gợi ý chi tiết và phù hợp hơn, vui lòng:
1. Truy cập https://platform.openai.com
2. Thêm payment method
3. Cập nhật API key mới vào User Secrets]",
                    Difficulty = "Medium",
                    EstimatedDays = 5
                });
            }

            return suggestions.Take(count).ToList();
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

        public Task<DocumentSummary> SummarizeDocumentAsync(
            string documentTitle, 
            string documentContent, 
            string summaryLevel = "medium")
        {
            return Task.FromResult(new DocumentSummary
            {
                Title = documentTitle + " [Mock Summary]",
                ShortSummary = "⚠️ Đây là tóm tắt mẫu. OpenAI API không khả dụng. Tài liệu này chứa các nội dung quan trọng cần được học tập.",
                KeyPoints = new List<KeyPoint>
                {
                    new KeyPoint
                    {
                        Title = "Điểm chính 1",
                        Content = "Nội dung mẫu cho điểm chính 1. [Mock Data]",
                        Importance = "High"
                    },
                    new KeyPoint
                    {
                        Title = "Điểm chính 2",
                        Content = "Nội dung mẫu cho điểm chính 2. [Mock Data]",
                        Importance = "Medium"
                    }
                },
                MainIdeas = new List<string>
                {
                    "Ý chính 1 của tài liệu [Mock]",
                    "Ý chính 2 của tài liệu [Mock]"
                },
                ImportantTerms = new List<string>
                {
                    "Thuật ngữ 1",
                    "Thuật ngữ 2"
                },
                DetailedSummary = "⚠️ Đây là tóm tắt chi tiết mẫu. OpenAI API không khả dụng. Vui lòng cấu hình API key để nhận tóm tắt thực tế từ AI.",
                SuggestedStudyQuestions = new List<StudyQuestion>
                {
                    new StudyQuestion
                    {
                        Question = "Câu hỏi tự kiểm tra mẫu?",
                        Purpose = "Kiểm tra hiểu biết cơ bản"
                    }
                },
                Conclusion = "Kết luận mẫu. Vui lòng cấu hình OpenAI API. [Mock Data]",
                EstimatedReadingMinutes = 5
            });
        }

        public Task<LearningPathSuggestion> SuggestLearningPathAsync(
            string studentName,
            string subjectName,
            List<StudentPerformance> performances,
            string goal = "improve",
            int durationWeeks = 4)
        {
            var avgScore = performances.Any() ? performances.Average(p => p.Score / p.MaxScore * 100) : 0;
            
            return Task.FromResult(new LearningPathSuggestion
            {
                Title = $"Lộ trình học {subjectName} - {durationWeeks} tuần [MOCK]",
                Overview = $"⚠️ Đây là lộ trình mẫu. OpenAI API không khả dụng. Lộ trình được thiết kế cho {studentName} với mục tiêu {goal}.",
                Analysis = new StudentAnalysis
                {
                    AverageScore = avgScore,
                    CurrentLevel = avgScore >= 80 ? "Advanced" : avgScore >= 60 ? "Intermediate" : "Beginner",
                    LearningStyle = "Visual & Practical [Mock]",
                    TopicsMastered = new List<string> { "Chủ đề 1 [Mock]" },
                    TopicsNeedImprovement = new List<string> { "Chủ đề 2 [Mock]" }
                },
                Weeks = Enumerable.Range(1, durationWeeks).Select(w => new LearningWeek
                {
                    WeekNumber = w,
                    Theme = $"Tuần {w}: Chủ đề mẫu [Mock]",
                    Goals = new List<string> { $"Mục tiêu {w}.1 [Mock]", $"Mục tiêu {w}.2 [Mock]" },
                    Activities = new List<LearningActivity>
                    {
                        new LearningActivity
                        {
                            Type = "Study",
                            Title = "Hoạt động học mẫu",
                            Description = "Mô tả mẫu [Mock Data]",
                            EstimatedMinutes = 60,
                            Difficulty = "Medium"
                        }
                    },
                    Assessment = "Đánh giá mẫu [Mock]"
                }).ToList(),
                StrengthAreas = new List<string> { "Điểm mạnh mẫu [Mock]" },
                ImprovementAreas = new List<string> { "Cần cải thiện mẫu [Mock]" },
                Milestones = new List<Milestone>
                {
                    new Milestone
                    {
                        Title = "Milestone mẫu",
                        Week = 2,
                        Description = "Mô tả mẫu [Mock]",
                        SuccessCriteria = new List<string> { "Tiêu chí mẫu [Mock]" }
                    }
                },
                RecommendedResources = new List<string> { "Tài liệu mẫu [Mock]" },
                Motivation = "Đây là lời động viên mẫu. Vui lòng cấu hình OpenAI API. [Mock Data]"
            });
        }

        public Task<DeadlineAlertSuggestion> AnalyzeDeadlinesAsync(
            string studentName,
            List<DeadlineInfo> upcomingDeadlines,
            StudentWorkload workload)
        {
            // Simple rule-based mock alert
            var criticalCount = upcomingDeadlines.Count(d => (d.DueDate - DateTime.Now).TotalHours <= 24);
            var status = criticalCount > 0 ? "Critical" : 
                        workload.AssignmentsDueThisWeek >= 3 ? "Busy" : 
                        workload.AssignmentsDueThisWeek > 0 ? "Manageable" : "Light";

            return Task.FromResult(new DeadlineAlertSuggestion
            {
                OverallStatus = status,
                AlertMessage = $"⚠️ Đây là cảnh báo mẫu [MOCK DATA]. {studentName} có {workload.AssignmentsDueThisWeek} deadline trong tuần này.",
                PrioritizedDeadlines = upcomingDeadlines
                    .OrderBy(d => d.DueDate)
                    .Select(d => new PrioritizedDeadline
                    {
                        AssignmentID = d.AssignmentID,
                        Title = d.Title,
                        Subject = d.Subject,
                        DueDate = d.DueDate,
                        Priority = (d.DueDate - DateTime.Now).TotalHours <= 24 ? "Critical" : 
                                  (d.DueDate - DateTime.Now).TotalHours <= 48 ? "High" : "Medium",
                        Reason = "Sắp xếp theo thời gian [Mock]",
                        SuggestedAction = "Hoàn thành ngay [Mock]",
                        EstimatedHoursNeeded = 2
                    })
                    .ToList(),
                Recommendations = new List<string>
                {
                    "Ưu tiên deadline gần nhất [Mock]",
                    "Phân chia thời gian hợp lý [Mock]",
                    "Vui lòng cấu hình OpenAI API để nhận phân tích thực tế"
                },
                TimeManagementAdvice = "Đây là lời khuyên mẫu. Vui lòng liên hệ giáo viên nếu cần hỗ trợ. [MOCK DATA]",
                NeedImmediateAction = criticalCount > 0
            });
        }
    }
}
