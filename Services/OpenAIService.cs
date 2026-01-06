using OpenAI.Chat;
using System.ClientModel;
using System.Text.Json;

namespace ClassStudyManagement.Services
{
    public class OpenAIService : IAIService
    {
        private readonly ChatClient _chatClient;
        private readonly string _model;
        private readonly int _maxTokens;
        private readonly float _temperature;

        public OpenAIService(IConfiguration configuration)
        {
            var apiKey = configuration["OpenAI:ApiKey"];
            _model = configuration["OpenAI:Model"] ?? "gpt-4o-mini";
            _maxTokens = int.Parse(configuration["OpenAI:MaxTokens"] ?? "2000");
            _temperature = float.Parse(configuration["OpenAI:Temperature"] ?? "0.7");

            if (string.IsNullOrEmpty(apiKey))
            {
                throw new ArgumentException("OpenAI API key is not configured.");
            }

            _chatClient = new ChatClient(_model, new ApiKeyCredential(apiKey));
        }

        public async Task<GradingResult> GradeSubmissionAsync(string assignmentTitle, string assignmentDescription, string submissionContent, double maxScore)
        {
            var systemPrompt = @"Bạn là một giáo viên chuyên nghiệp có kinh nghiệm chấm bài. Nhiệm vụ của bạn là đánh giá bài làm của học sinh một cách công bằng, khách quan và xây dựng.

Hãy trả lời trong format JSON (chỉ JSON, không text khác):
{
  ""suggestedScore"": điểm_đề_xuất (số thực),
  ""feedback"": ""Nhận xét chi tiết về bài làm"",
  ""criteria"": [
    {
      ""name"": ""Tiêu chí 1"",
      ""score"": điểm_đạt,
      ""maxScore"": điểm_tối_đa,
      ""comment"": ""Nhận xét chi tiết""
    }
  ],
  ""overallComment"": ""Đánh giá tổng quan"",
  ""strengths"": [""Điểm mạnh 1"", ""Điểm mạnh 2""],
  ""improvements"": [""Cần cải thiện 1"", ""Cần cải thiện 2""],
  ""grade"": ""Xuất sắc/Tốt/Trung bình/Yếu""
}

Tiêu chí đánh giá:
1. **Nội dung kiến thức** (40%): Độ chính xác, đầy đủ của kiến thức
2. **Tư duy & phân tích** (30%): Khả năng phân tích, suy luận logic
3. **Trình bày** (20%): Cấu trúc, ngôn ngữ, hình thức
4. **Sáng tạo** (10%): Ý tưởng độc đáo, cách tiếp cận mới

Nguyên tắc chấm điểm:
- Công bằng, khách quan
- Có căn cứ rõ ràng
- Khuyến khích và xây dựng
- Chỉ ra điểm mạnh và cần cải thiện
- Đề xuất hướng phát triển";

            var userPrompt = $@"Hãy chấm bài làm của học sinh với thông tin sau:

**BÀI TẬP**: {assignmentTitle}

**YÊU CẦU BÀI TẬP**:
{assignmentDescription}

**BÀI LÀM CỦA HỌC SINH**:
{submissionContent}

**ĐIỂM TỐI ĐA**: {maxScore}

Yêu cầu đánh giá:
- Đọc kỹ yêu cầu bài tập và bài làm
- Đánh giá theo 4 tiêu chí trên
- Đề xuất điểm số hợp lý (từ 0 đến {maxScore})
- Đưa ra nhận xét chi tiết, xây dựng
- Chỉ ra rõ điểm mạnh và điểm cần cải thiện
- Khuyến khích học sinh phát triển

Lưu ý: Điểm đề xuất phải là số thực, làm tròn đến 0.25 (ví dụ: 7.25, 8.5, 9.75)";

            try
            {
                var messages = new List<ChatMessage>
                {
                    new SystemChatMessage(systemPrompt),
                    new UserChatMessage(userPrompt)
                };

                var completionOptions = new ChatCompletionOptions
                {
                    MaxOutputTokenCount = _maxTokens,
                    Temperature = 0.3f // Lower temperature for more consistent grading
                };

                var completion = await _chatClient.CompleteChatAsync(messages, completionOptions);
                var responseContent = completion.Value.Content[0].Text;

                // Parse JSON response
                var result = JsonSerializer.Deserialize<GradingResult>(
                    responseContent,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

                if (result != null)
                {
                    // Làm tròn điểm đến 0.25
                    result.SuggestedScore = Math.Round(result.SuggestedScore * 4) / 4;
                    
                    // Đảm bảo điểm không vượt quá maxScore
                    if (result.SuggestedScore > maxScore)
                        result.SuggestedScore = maxScore;
                    
                    // Đảm bảo điểm không âm
                    if (result.SuggestedScore < 0)
                        result.SuggestedScore = 0;

                    return result;
                }

                throw new Exception("Không thể parse kết quả từ AI");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OpenAI API Error: {ex.Message}");
                
                // Fallback response
                return new GradingResult
                {
                    SuggestedScore = maxScore * 0.7, // Default 70%
                    Feedback = "⚠️ Không thể kết nối với AI để chấm bài tự động. Vui lòng chấm thủ công.",
                    OverallComment = "Hệ thống AI tạm thời không khả dụng. Giáo viên vui lòng xem xét và chấm điểm thủ công.",
                    Grade = "Chưa đánh giá",
                    Criteria = new List<GradingCriterion>
                    {
                        new GradingCriterion
                        {
                            Name = "Tổng quan",
                            Score = maxScore * 0.7,
                            MaxScore = maxScore,
                            Comment = "Cần đánh giá thủ công"
                        }
                    },
                    Strengths = new List<string> { "Đã nộp bài đầy đủ" },
                    Improvements = new List<string> { "Cần đánh giá chi tiết bởi giáo viên" }
                };
            }
        }

        public async Task<List<AssignmentSuggestion>> SuggestAssignmentsAsync(string subjectName, string? subjectDescription = null, int count = 5)
        {
            var systemPrompt = @"Bạn là một trợ lý giáo dục AI chuyên nghiệp. Nhiệm vụ của bạn là gợi ý các bài tập phù hợp cho học sinh dựa trên môn học được cung cấp.

Hãy trả lời trong format JSON array với cấu trúc sau (chỉ trả về JSON, không thêm text khác):
[
  {
    ""title"": ""Tiêu đề bài tập"",
    ""description"": ""Mô tả chi tiết bài tập (300-500 từ)"",
    ""difficulty"": ""Easy/Medium/Hard"",
    ""estimatedDays"": số_ngày
  }
]

Yêu cầu:
- Tạo bài tập phù hợp với trình độ học sinh Việt Nam
- Mô tả rõ ràng, có cấu trúc: mục tiêu, yêu cầu, hướng dẫn
- Đa dạng về độ khó và hình thức
- Sử dụng tiếng Việt chuẩn, dễ hiểu";

            var userPrompt = $@"Hãy gợi ý {count} bài tập cho môn học: {subjectName}
{(!string.IsNullOrEmpty(subjectDescription) ? $"Mô tả môn học: {subjectDescription}" : "")}

Các bài tập cần:
- Phù hợp với chương trình học Việt Nam
- Có độ khó từ dễ đến khó
- Thực tế và có tính ứng dụng
- Phát triển tư duy phản biện";

            try
            {
                var messages = new List<ChatMessage>
                {
                    new SystemChatMessage(systemPrompt),
                    new UserChatMessage(userPrompt)
                };

                var completionOptions = new ChatCompletionOptions
                {
                    MaxOutputTokenCount = _maxTokens,
                    Temperature = _temperature
                };

                var completion = await _chatClient.CompleteChatAsync(messages, completionOptions);
                var responseContent = completion.Value.Content[0].Text;

                // Parse JSON response
                var suggestions = JsonSerializer.Deserialize<List<AssignmentSuggestion>>(
                    responseContent,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

                return suggestions ?? new List<AssignmentSuggestion>();
            }
            catch (Exception ex)
            {
                // Log error
                Console.WriteLine($"OpenAI API Error: {ex.Message}");
                throw new Exception("Không thể kết nối với OpenAI API. Vui lòng thử lại sau.", ex);
            }
        }

        public async Task<List<Question>> GenerateQuestionsAsync(string topic, string difficulty, int count = 10) 
        { 
            var difficultyText = difficulty.ToLower() switch
            {
                "easy" => "dễ",
                "medium" => "trung bình",
                "hard" => "khó",
                _ => "trung bình"
            };

            var systemPrompt = @"Bạn là một giáo viên chuyên nghiệp, nhiệm vụ là tạo câu hỏi kiểm tra kiến thức cho học sinh.

Hãy trả lời trong format JSON array (chỉ JSON, không text khác):
[
  {
    ""questionText"": ""Nội dung câu hỏi"",
    ""type"": ""MultipleChoice/TrueFalse/ShortAnswer/Essay"",
    ""options"": [""A"", ""B"", ""C"", ""D""] hoặc [""Đúng"", ""Sai""] hoặc [],
    ""correctAnswer"": ""Đáp án đúng"",
    ""explanation"": ""Giải thích chi tiết tại sao đáp án này đúng""
  }
]

Yêu cầu:
- Câu hỏi rõ ràng, không gây nhầm lẫn
- Đáp án chính xác và giải thích chi tiết
- Phù hợp với trình độ học sinh Việt Nam
- Đa dạng về loại câu hỏi";

            var userPrompt = $@"Tạo {count} câu hỏi về chủ đề: {topic}
Độ khó: {difficultyText}

Phân bố câu hỏi:
- 60% trắc nghiệm (4 đáp án A, B, C, D)
- 20% đúng/sai
- 10% tự luận ngắn
- 10% tự luận dài

Đảm bảo câu hỏi:
- Kiểm tra được kiến thức và kỹ năng tư duy
- Có độ phân biệt rõ ràng
- Đáp án và giải thích chính xác";

            try
            {
                var messages = new List<ChatMessage>
                {
                    new SystemChatMessage(systemPrompt),
                    new UserChatMessage(userPrompt)
                };

                var completionOptions = new ChatCompletionOptions
                {
                    MaxOutputTokenCount = _maxTokens,
                    Temperature = _temperature
                };

                var completion = await _chatClient.CompleteChatAsync(messages, completionOptions);
                var responseContent = completion.Value.Content[0].Text;

                // Parse JSON response
                var questions = JsonSerializer.Deserialize<List<Question>>(
                    responseContent,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

                return questions ?? new List<Question>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OpenAI API Error: {ex.Message}");
                throw new Exception("Không thể tạo câu hỏi. Vui lòng thử lại sau.", ex);
            }
        }

        public async Task<string> GenerateAssignmentDescriptionAsync(string title, string subjectName, string level = "intermediate")
        {
            var levelText = level.ToLower() switch
            {
                "beginner" => "cơ bản",
                "intermediate" => "trung cấp",
                "advanced" => "nâng cao",
                _ => "trung cấp"
            };

            var systemPrompt = @"Bạn là một giáo viên có kinh nghiệm, nhiệm vụ là tạo mô tả chi tiết cho bài tập.

Cấu trúc mô tả bài tập:
1. 🎯 MỤC TIÊU (2-3 mục tiêu cụ thể)
2. 📝 YÊU CẦU (Liệt kê yêu cầu rõ ràng)
3. 💡 HƯỚNG DẪN (Các bước thực hiện)
4. 📋 TIÊU CHÍ ĐÁNH GIÁ (Cách chấm điểm)
5. 📚 TÀI LIỆU THAM KHẢO (Nếu cần)
6. ⏰ THỜI GIAN DỰ KIẾN

Yêu cầu:
- Rõ ràng, dễ hiểu
- Khuyến khích tư duy sáng tạo
- Phù hợp với trình độ học sinh";

            var userPrompt = $@"Tạo mô tả chi tiết cho bài tập:
Tiêu đề: {title}
Môn học: {subjectName}
Trình độ: {levelText}

Mô tả cần đầy đủ, chi tiết (400-600 từ) và khuyến khích học sinh tự học, tư duy.";

            try
            {
                var messages = new List<ChatMessage>
                {
                    new SystemChatMessage(systemPrompt),
                    new UserChatMessage(userPrompt)
                };

                var completionOptions = new ChatCompletionOptions
                {
                    MaxOutputTokenCount = _maxTokens,
                    Temperature = _temperature
                };

                var completion = await _chatClient.CompleteChatAsync(messages, completionOptions);
                return completion.Value.Content[0].Text;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OpenAI API Error: {ex.Message}");
                return $@"📚 BÀI TẬP: {title.ToUpper()}

🎯 MỤC TIÊU:
- Củng cố kiến thức về {title}
- Phát triển kỹ năng tư duy và giải quyết vấn đề

📝 YÊU CẦU:
- Hoàn thành đầy đủ các bài tập
- Trình bày rõ ràng, logic
- Giải thích cách làm chi tiết

⚠️ LƯU Ý: Không thể tạo mô tả tự động. Vui lòng bổ sung thông tin chi tiết.";
            }
        }

        // Thêm method vào cuối class OpenAIService

        public async Task<PlagiarismResult> CheckPlagiarismAsync(string submissionContent, List<string> otherSubmissions)
        {
            var systemPrompt = @"Bạn là một chuyên gia phát hiện đạo văn (plagiarism detection) có kinh nghiệm. Nhiệm vụ của bạn là phân tích và so sánh các bài làm để phát hiện dấu hiệu sao chép.

Hãy trả lời trong format JSON (chỉ JSON, không text khác):
{
  ""similarityPercentage"": phần_trăm_tương_đồng (0-100),
  ""riskLevel"": ""Low/Medium/High/Very High"",
  ""matches"": [
    {
      ""submissionIndex"": index_bài_giống,
      ""similarityScore"": điểm_tương_đồng (0-100),
      ""commonPhrases"": [""cụm từ 1"", ""cụm từ 2""],
      ""description"": ""Mô tả chi tiết""
    }
  ],
  ""analysis"": ""Phân tích chi tiết về sự tương đồng"",
  ""suspiciousSections"": [""Đoạn nghi ngờ 1"", ""Đoạn nghi ngờ 2""],
  ""isSuspicious"": true/false,
  ""recommendation"": ""Khuyến nghị cho giáo viên""
}

Tiêu chí đánh giá:
1. **Tương đồng từ ngữ** (30%): Sử dụng cùng từ, cụm từ đặc trưng
2. **Cấu trúc câu** (25%): Cách sắp xếp ý tưởng, luận điểm
3. **Ý tưởng chính** (25%): Nội dung, quan điểm giống nhau
4. **Phong cách viết** (20%): Cách diễn đạt, giọng văn

Mức độ nghi ngờ:
- Low (0-25%): Tự nhiên, không đáng ngờ
- Medium (26-50%): Có một số điểm tương đồng, cần xem xét
- High (51-75%): Nhiều điểm giống nhau, khả năng cao đạo văn
- Very High (76-100%): Gần như giống hệt, rất nghi ngờ

Lưu ý:
- Phân biệt giữa sao chép và hiểu bài tương tự
- Xem xét ngữ cảnh và yêu cầu bài tập
- Đưa ra bằng chứng cụ thể, không phán xét tùy tiện";

            var otherSubmissionsText = string.Join("\n\n---BÀI KHÁC---\n\n",
                otherSubmissions.Select((s, i) => $"[Bài {i + 1}]:\n{s}"));

            var userPrompt = $@"Hãy kiểm tra đạo văn cho bài làm sau và so sánh với các bài khác:

**BÀI CẦN KIỂM TRA**:
{submissionContent}

**CÁC BÀI KHÁC ĐỂ SO SÁNH**:
{otherSubmissionsText}

Yêu cầu:
- So sánh bài cần kiểm tra với từng bài khác
- Tính toán % tương đồng chính xác
- Chỉ ra các đoạn/cụm từ giống nhau cụ thể
- Phân tích có phải đạo văn hay chỉ là hiểu bài tương tự
- Đưa ra khuyến nghị rõ ràng cho giáo viên

Lưu ý: 
- Nếu không có bài nào đủ tương đồng (< 25%), đặt riskLevel = ""Low""
- Chỉ đánh dấu isSuspicious = true khi có bằng chứ rõ ràng";

            try
            {
                var messages = new List<ChatMessage>
        {
            new SystemChatMessage(systemPrompt),
            new UserChatMessage(userPrompt)
        };

                var completionOptions = new ChatCompletionOptions
                {
                    MaxOutputTokenCount = _maxTokens,
                    Temperature = 0.2f // Very low temperature for consistent analysis
                };

                var completion = await _chatClient.CompleteChatAsync(messages, completionOptions);
                var responseContent = completion.Value.Content[0].Text;

                // Parse JSON response
                var result = JsonSerializer.Deserialize<PlagiarismResult>(
                    responseContent,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

                if (result != null)
                {
                    // Đảm bảo similarityPercentage trong khoảng 0-100
                    if (result.SimilarityPercentage > 100)
                        result.SimilarityPercentage = 100;
                    if (result.SimilarityPercentage < 0)
                        result.SimilarityPercentage = 0;

                    return result;
                }

                throw new Exception("Không thể parse kết quả từ AI");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OpenAI API Error: {ex.Message}");

                // Fallback response
                return new PlagiarismResult
                {
                    SimilarityPercentage = 0,
                    RiskLevel = "Unknown",
                    Analysis = "⚠️ Không thể kết nối với AI để kiểm tra đạo văn. Vui lòng kiểm tra thủ công.",
                    IsSuspicious = false,
                    Recommendation = "Hệ thống AI tạm thời không khả dụng. Giáo viên vui lòng xem xét và so sánh các bài làm thủ công.",
                    Matches = new List<SimilarMatch>(),
                    SuspiciousSections = new List<string>()
                };
            }
        }

        public async Task<ChatbotResponse> ChatAsync(string question, string? subject = null, List<ChatMessage>? conversationHistory = null)
        {
            var systemPrompt = $@"Bạn là một trợ lý học tập AI thông minh, chuyên nghiệp và thân thiện. Nhiệm vụ của bạn là giúp học sinh giải đáp thắc mắc về bài học.

{(!string.IsNullOrEmpty(subject) ? $"Bối cảnh: Học sinh đang học môn **{subject}**" : "")}

Nguyên tắc trả lời:
1. **Giải thích rõ ràng**: Dùng ngôn ngữ đơn giản, dễ hiểu
2. **Có ví dụ minh họa**: Đưa ra ví dụ cụ thể, thực tế
3. **Khuyến khích tư duy**: Hướng dẫn cách tự giải quyết vấn đề
4. **Kiểm tra hiểu bài**: Đề xuất câu hỏi để học sinh tự kiểm tra
5. **Động viên**: Luôn khích lệ, tạo động lực học tập

Cấu trúc câu trả lời:
- Trả lời trực tiếp câu hỏi
- Giải thích chi tiết với ví dụ
- Liên kết với kiến thức liên quan
- Đề xuất câu hỏi mở rộng
- Gợi ý tài liệu tham khảo

Lưu ý:
- KHÔNG trả lời trực tiếp bài tập/đề thi - chỉ hướng dẫn cách làm
- Phát hiện nếu học sinh hỏi đáp án → Khuyến khích tự làm
- Sử dụng emoji phù hợp để thân thiện
- Trả lời bằng tiếng Việt chuẩn

Trả lời trong format JSON:
{{
  ""answer"": ""Câu trả lời chi tiết với giải thích"",
  ""relatedTopics"": [""Chủ đề liên quan 1"", ""Chủ đề liên quan 2""],
  ""suggestedQuestions"": [""Câu hỏi gợi ý 1"", ""Câu hỏi gợi ý 2""],
  ""resources"": [
    {{
      ""title"": ""Tiêu đề tài liệu"",
      ""description"": ""Mô tả ngắn"",
      ""type"": ""Video/Article/Exercise""
    }}
  ],
  ""explanation"": ""Giải thích bổ sung nếu cần"",
  ""isConfident"": true/false
}}";

            // Build conversation history
            var messages = new List<ChatMessage>
    {
        new SystemChatMessage(systemPrompt)
    };

            // Add previous conversation
            if (conversationHistory != null && conversationHistory.Any())
            {
                foreach (var msg in conversationHistory.TakeLast(5)) // Chỉ lấy 5 tin nhắn gần nhất
                {
                    messages.Add(msg);
                }
            }

            // Add current question
            var userPrompt = $@"Câu hỏi của học sinh: {question}

Hãy trả lời câu hỏi một cách chi tiết, dễ hiểu và hữu ích. Nhớ:
- Giải thích từng bước rõ ràng
- Đưa ra ví dụ minh họa
- Khuyến khích học sinh tự suy nghĩ
- Gợi ý cách học thêm về chủ đề này
- Nếu câu hỏi yêu cầu đáp án trực tiếp → Hướng dẫn cách làm thay vì cho đáp án";

            messages.Add(new UserChatMessage(userPrompt));

            try
            {
                var completionOptions = new ChatCompletionOptions
                {
                    MaxOutputTokenCount = _maxTokens,
                    Temperature = 0.7f // Balanced temperature for helpful responses
                };

                var completion = await _chatClient.CompleteChatAsync(messages, completionOptions);
                var responseContent = completion.Value.Content[0].Text;

                // Try to parse as JSON
                try
                {
                    var result = JsonSerializer.Deserialize<ChatbotResponse>(
                        responseContent,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                    );

                    if (result != null)
                    {
                        return result;
                    }
                }
                catch
                {
                    // If JSON parsing fails, return plain text as answer
                    return new ChatbotResponse
                    {
                        Answer = responseContent,
                        IsConfident = true,
                        SuggestedQuestions = new List<string>
                {
                    "Bạn có thể giải thích thêm không?",
                    "Cho tôi một ví dụ khác được không?",
                    "Có cách nào dễ hiểu hơn không?"
                }
                    };
                }

                throw new Exception("Không thể parse response");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OpenAI API Error: {ex.Message}");

                return new ChatbotResponse
                {
                    Answer = "⚠️ Xin lỗi, tôi đang gặp sự cố kỹ thuật. Vui lòng thử lại sau hoặc liên hệ giáo viên để được hỗ trợ.",
                    IsConfident = false,
                    SuggestedQuestions = new List<string>
            {
                "Bạn có thể thử hỏi lại sau được không?",
                "Hoặc liên hệ giáo viên để được giúp đỡ trực tiếp"
            }
                };
            }
        }
    }
}
