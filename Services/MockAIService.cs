namespace ClassStudyManagement.Services
{
    public class MockAIService : IAIService
    {
        public async Task<List<AssignmentSuggestion>> SuggestAssignmentsAsync(string subjectName, string? subjectDescription = null, int count = 5)
        {
            // Simulate API call delay
            await Task.Delay(1000);

            var suggestions = new List<AssignmentSuggestion>();

            // Dựa vào tên môn học để tạo gợi ý
            if (subjectName.Contains("Toán", StringComparison.OrdinalIgnoreCase) || 
                subjectName.Contains("Math", StringComparison.OrdinalIgnoreCase))
            {
                suggestions.AddRange(new[]
                {
                    new AssignmentSuggestion
                    {
                        Title = "Giải hệ phương trình bậc nhất",
                        Description = "Bài tập yêu cầu học sinh giải các hệ phương trình bậc nhất hai ẩn bằng phương pháp thế và phương pháp cộng đại số. Bao gồm 10 bài tập từ cơ bản đến nâng cao.",
                        Difficulty = "Medium",
                        EstimatedDays = 7
                    },
                    new AssignmentSuggestion
                    {
                        Title = "Bài tập về hàm số bậc hai",
                        Description = "Khảo sát và vẽ đồ thị hàm số bậc hai y = ax² + bx + c. Xác định đỉnh, trục đối xứng, và các điểm đặc biệt của parabol.",
                        Difficulty = "Hard",
                        EstimatedDays = 10
                    },
                    new AssignmentSuggestion
                    {
                        Title = "Bất phương trình và ứng dụng",
                        Description = "Giải các bất phương trình bậc nhất và bậc hai. Áp dụng vào các bài toán thực tế về kinh tế và đời sống.",
                        Difficulty = "Medium",
                        EstimatedDays = 7
                    },
                    new AssignmentSuggestion
                    {
                        Title = "Hình học không gian - Thể tích khối đa diện",
                        Description = "Tính thể tích các khối đa diện: hình chóp, hình lăng trụ. Bài tập kèm hình vẽ minh họa và yêu cầu chứng minh.",
                        Difficulty = "Hard",
                        EstimatedDays = 14
                    },
                    new AssignmentSuggestion
                    {
                        Title = "Phép biến đổi đại số",
                        Description = "Rút gọn biểu thức, phân tích đa thức thành nhân tử, và các phép biến đổi đại số cơ bản.",
                        Difficulty = "Easy",
                        EstimatedDays = 5
                    }
                });
            }
            else if (subjectName.Contains("Văn", StringComparison.OrdinalIgnoreCase) || 
                     subjectName.Contains("Literature", StringComparison.OrdinalIgnoreCase))
            {
                suggestions.AddRange(new[]
                {
                    new AssignmentSuggestion
                    {
                        Title = "Phân tích tác phẩm 'Vợ chồng A Phủ'",
                        Description = "Phân tích nghệ thuật miêu tả tâm lý nhân vật và thông điệp nhân văn trong truyện ngắn 'Vợ chồng A Phủ' của Tô Hoài. Yêu cầu bài văn từ 500-700 chữ.",
                        Difficulty = "Medium",
                        EstimatedDays = 7
                    },
                    new AssignmentSuggestion
                    {
                        Title = "Viết bài văn nghị luận xã hội",
                        Description = "Viết bài văn nghị luận về một vấn đề xã hội đang được quan tâm hiện nay. Áp dụng kỹ năng lập luận, dẫn chứng và triển khai ý.",
                        Difficulty = "Hard",
                        EstimatedDays = 10
                    },
                    new AssignmentSuggestion
                    {
                        Title = "Làm văn tả người thân",
                        Description = "Tả chân dung người thân mà em yêu quý. Chú ý đến việc miêu tả ngoại hình, tính cách và truyền tải cảm xúc.",
                        Difficulty = "Easy",
                        EstimatedDays = 5
                    },
                    new AssignmentSuggestion
                    {
                        Title = "Phân tích thơ 'Ánh trăng' của Nguyễn Duy",
                        Description = "Phân tích hình ảnh và giá trị nghệ thuật của bài thơ 'Ánh trăng'. Nêu cảm nhận cá nhân về thông điệp của tác phẩm.",
                        Difficulty = "Medium",
                        EstimatedDays = 7
                    },
                    new AssignmentSuggestion
                    {
                        Title = "Nghị luận về tác dụng của đọc sách",
                        Description = "Viết bài văn nghị luận về vai trò và tác dụng của việc đọc sách đối với sự phát triển con người.",
                        Difficulty = "Medium",
                        EstimatedDays = 7
                    }
                });
            }
            else if (subjectName.Contains("Anh", StringComparison.OrdinalIgnoreCase) || 
                     subjectName.Contains("English", StringComparison.OrdinalIgnoreCase))
            {
                suggestions.AddRange(new[]
                {
                    new AssignmentSuggestion
                    {
                        Title = "Write an essay about your dream job",
                        Description = "Write a 300-word essay describing your dream job, including why you want this job, what skills you need, and how you plan to achieve it.",
                        Difficulty = "Medium",
                        EstimatedDays = 7
                    },
                    new AssignmentSuggestion
                    {
                        Title = "Grammar Practice: Present Perfect Tense",
                        Description = "Complete exercises on Present Perfect tense usage, including positive, negative, and question forms. Practice with time expressions.",
                        Difficulty = "Easy",
                        EstimatedDays = 5
                    },
                    new AssignmentSuggestion
                    {
                        Title = "Reading Comprehension: Climate Change",
                        Description = "Read an article about climate change and answer comprehension questions. Summarize the main points in your own words.",
                        Difficulty = "Medium",
                        EstimatedDays = 7
                    },
                    new AssignmentSuggestion
                    {
                        Title = "Speaking Project: School Life Presentation",
                        Description = "Prepare a 5-minute presentation about your school life, including daily routines, favorite subjects, and extracurricular activities.",
                        Difficulty = "Hard",
                        EstimatedDays = 10
                    },
                    new AssignmentSuggestion
                    {
                        Title = "Vocabulary Building: Technology Terms",
                        Description = "Learn 50 new vocabulary words related to technology. Create sentences and a short paragraph using at least 20 of these words.",
                        Difficulty = "Easy",
                        EstimatedDays = 5
                    }
                });
            }
            else
            {
                // Generic suggestions for other subjects
                suggestions.AddRange(new[]
                {
                    new AssignmentSuggestion
                    {
                        Title = $"Bài tập tổng hợp {subjectName}",
                        Description = $"Bài tập ôn tập và củng cố kiến thức cơ bản về {subjectName}. Bao gồm lý thuyết và bài tập thực hành.",
                        Difficulty = "Medium",
                        EstimatedDays = 7
                    },
                    new AssignmentSuggestion
                    {
                        Title = $"Dự án nghiên cứu {subjectName}",
                        Description = $"Thực hiện một dự án nghiên cứu nhỏ về một chủ đề trong {subjectName}. Trình bày kết quả dưới dạng báo cáo hoặc slide.",
                        Difficulty = "Hard",
                        EstimatedDays = 14
                    },
                    new AssignmentSuggestion
                    {
                        Title = $"Bài kiểm tra giữa kỳ {subjectName}",
                        Description = $"Bài kiểm tra đánh giá kiến thức đã học trong nửa đầu khóa học {subjectName}.",
                        Difficulty = "Medium",
                        EstimatedDays = 7
                    }
                });
            }

            return suggestions.Take(count).ToList();
        }

        public async Task<List<Question>> GenerateQuestionsAsync(string topic, string difficulty, int count = 10)
        {
            // Simulate API call delay
            await Task.Delay(1500);

            var questions = new List<Question>();
            var random = new Random();

            for (int i = 0; i < count; i++)
            {
                var questionTypes = new[] { "MultipleChoice", "TrueFalse", "ShortAnswer" };
                var type = questionTypes[random.Next(questionTypes.Length)];

                if (type == "MultipleChoice")
                {
                    questions.Add(new Question
                    {
                        QuestionText = $"Câu hỏi {i + 1}: Khái niệm nào sau đây liên quan đến {topic}?",
                        Type = "MultipleChoice",
                        Options = new List<string>
                        {
                            $"Khái niệm A về {topic}",
                            $"Khái niệm B về {topic}",
                            $"Khái niệm C về {topic}",
                            $"Khái niệm D về {topic}"
                        },
                        CorrectAnswer = $"Khái niệm A về {topic}",
                        Explanation = $"Đây là khái niệm đúng về {topic} vì..."
                    });
                }
                else if (type == "TrueFalse")
                {
                    questions.Add(new Question
                    {
                        QuestionText = $"Câu {i + 1}: {topic} là một khái niệm quan trọng trong chương trình học.",
                        Type = "TrueFalse",
                        Options = new List<string> { "Đúng", "Sai" },
                        CorrectAnswer = "Đúng",
                        Explanation = $"Câu này đúng vì {topic} đóng vai trò..."
                    });
                }
                else
                {
                    questions.Add(new Question
                    {
                        QuestionText = $"Câu {i + 1}: Hãy giải thích khái niệm {topic}?",
                        Type = "ShortAnswer",
                        Options = new List<string>(),
                        CorrectAnswer = $"Định nghĩa và giải thích về {topic}...",
                        Explanation = $"Câu trả lời mẫu cho câu hỏi về {topic}..."
                    });
                }
            }

            return questions;
        }

        public async Task<string> GenerateAssignmentDescriptionAsync(string title, string subjectName, string level = "intermediate")
        {
            // Simulate API call delay
            await Task.Delay(800);

            var description = $@"📚 BÀI TẬP: {title.ToUpper()}

🎯 MỤC TIÊU:
- Củng cố kiến thức về {title}
- Phát triển tư duy và kỹ năng giải quyết vấn đề
- Áp dụng lý thuyết vào thực tế

📝 YÊU CẦU:
1. Hoàn thành tất cả các bài tập được giao
2. Trình bày rõ ràng, mạch lạc
3. Giải thích chi tiết cách giải
4. Nộp bài đúng hạn

💡 HƯỚNG DẪN:
- Đọc kỹ đề bài trước khi làm
- Ôn tập lý thuyết liên quan
- Tham khảo tài liệu nếu cần
- Làm việc nghiêm túc và tự giác

📌 CHÚ Ý:
- Bài tập này được tạo bởi AI để hỗ trợ giảng dạy
- Mọi thắc mắc xin liên hệ giáo viên
- Chúc các em học tốt!";

            return description;
        }
    }
}
