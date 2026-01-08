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
        private readonly string _apiKey;

        public OpenAIService(IConfiguration configuration)
        {
            var apiKey = configuration["OpenAI:ApiKey"];
            _model = configuration["OpenAI:Model"] ?? "gpt-4o-mini";
            _maxTokens = int.Parse(configuration["OpenAI:MaxTokens"] ?? "2000");
            _temperature = float.Parse(configuration["OpenAI:Temperature"] ?? "0.7");

            _apiKey = apiKey;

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
        Console.WriteLine($"[OpenAI] Calling API with model: {_model}");
        Console.WriteLine($"[OpenAI] API Key (first 10 chars): {_apiKey?.Substring(0, Math.Min(10, _apiKey?.Length ?? 0))}...");
        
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

        Console.WriteLine($"[OpenAI] Response received successfully");

        // Parse JSON response
        var suggestions = JsonSerializer.Deserialize<List<AssignmentSuggestion>>(
            responseContent,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        );

        return suggestions ?? new List<AssignmentSuggestion>();
    }
    catch (Exception ex)
    {
        // Log chi tiết lỗi
        Console.WriteLine($"[OpenAI] ERROR Type: {ex.GetType().Name}");
        Console.WriteLine($"[OpenAI] ERROR Message: {ex.Message}");
        Console.WriteLine($"[OpenAI] ERROR StackTrace: {ex.StackTrace}");
        
        if (ex.InnerException != null)
        {
            Console.WriteLine($"[OpenAI] INNER ERROR: {ex.InnerException.Message}");
        }
        
        throw new Exception($"Không thể kết nối với OpenAI API: {ex.Message}", ex);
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

        public async Task<DocumentSummary> SummarizeDocumentAsync(string documentTitle, string documentContent, string summaryLevel = "medium")
        {
            var levelDescription = summaryLevel.ToLower() switch
            {
                "brief" => "rất ngắn gọn (1-2 đoạn)",
                "medium" => "trung bình (3-5 điểm chính)",
                "detailed" => "chi tiết (đầy đủ các khía cạnh)",
                _ => "trung bình"
            };

            var systemPrompt = @"Bạn là một chuyên gia tóm tắt tài liệu học thuật. Nhiệm vụ của bạn là phân tích và tóm tắt tài liệu một cách hiệu quả, giúp học sinh nắm bắt nội dung chính nhanh chóng.

Hãy trả lời trong format JSON (chỉ JSON, không text khác):
{
  ""title"": ""Tiêu đề tóm tắt"",
  ""shortSummary"": ""Tóm tắt ngắn gọn trong 2-3 câu"",
  ""keyPoints"": [
    {
      ""title"": ""Điểm chính 1"",
      ""content"": ""Giải thích chi tiết"",
      ""importance"": ""High/Medium/Low""
    }
  ],
  ""mainIdeas"": [""Ý chính 1"", ""Ý chính 2""],
  ""importantTerms"": [""Thuật ngữ 1"", ""Thuật ngữ 2""],
  ""detailedSummary"": ""Tóm tắt chi tiết đầy đủ"",
  ""suggestedStudyQuestions"": [
    {
      ""question"": ""Câu hỏi tự kiểm tra"",
      ""purpose"": ""Mục đích câu hỏi""
    }
  ],
  ""conclusion"": ""Kết luận tổng quan"",
  ""estimatedReadingMinutes"": số_phút_đọc_gốc
}

Nguyên tắc tóm tắt:
1. **Chính xác**: Không bóp méo nội dung gốc
2. **Rõ ràng**: Dùng ngôn ngữ dễ hiểu
3. **Có cấu trúc**: Sắp xếp logic, mạch lạc
4. **Nổi bật trọng tâm**: Phân biệt ý chính và phụ
5. **Hữu ích**: Giúp học sinh học tập hiệu quả

Lưu ý:
- Giữ nguyên thuật ngữ quan trọng
- Đánh dấu mức độ quan trọng của từng điểm
- Đề xuất câu hỏi để tự kiểm tra hiểu bài
- Ước tính thời gian đọc tài liệu gốc (từ 200-250 từ/phút)

";

            var userPrompt = $@"Hãy tóm tắt tài liệu sau:

**TIÊU ĐỀ**: {documentTitle}

**NỘI DUNG TÀI LIỆU**:
{documentContent}

**MỨC ĐỘ TÓM TẮT**: {levelDescription}

Yêu cầu:
- Đọc và phân tích toàn bộ nội dung
- Xác định ý chính và ý phụ
- Tóm tắt theo mức độ yêu cầu
- Liệt kê các thuật ngữ quan trọng
- Đề xuất 3-5 câu hỏi tự kiểm tra
- Ước tính thời gian đọc tài liệu gốc (từ 200-250 từ/phút)

Lưu ý: Tóm tắt phải giúp học sinh hiểu nhanh nội dung chính và biết cần tập trung vào phần nào.";

            try
            {
                var messages = new List<ChatMessage>
        {
            new SystemChatMessage(systemPrompt),
            new UserChatMessage(userPrompt)
        };

                var completionOptions = new ChatCompletionOptions
                {
                    MaxOutputTokenCount = 3000, // Tăng lên để tóm tắt chi tiết
                    Temperature = 0.5f // Medium temperature for balanced creativity
                };

                var completion = await _chatClient.CompleteChatAsync(messages, completionOptions);
                var responseContent = completion.Value.Content[0].Text;

                // Parse JSON response
                var result = JsonSerializer.Deserialize<DocumentSummary>(
                    responseContent,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

                if (result != null)
                {
                    return result;
                }

                throw new Exception("Không thể parse kết quả từ AI");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OpenAI API Error: {ex.Message}");

                // Fallback response
                return new DocumentSummary
                {
                    Title = documentTitle,
                    ShortSummary = "⚠️ Không thể kết nối với AI để tóm tắt tự động. Vui lòng đọc tài liệu gốc.",
                    KeyPoints = new List<KeyPoint>
            {
                new KeyPoint
                {
                    Title = "Lỗi hệ thống",
                    Content = "Hệ thống AI tạm thời không khả dụng. Vui lòng thử lại sau hoặc đọc tài liệu gốc.",
                    Importance = "High"
                }
            },
                    MainIdeas = new List<string> { "Không thể tóm tắt tự động" },
                    ImportantTerms = new List<string>(),
                    DetailedSummary = "Vui lòng đọc tài liệu gốc để nắm bắt nội dung đầy đủ.",
                    SuggestedStudyQuestions = new List<StudyQuestion>(),
                    Conclusion = "Hệ thống AI đang gặp sự cố.",
                    EstimatedReadingMinutes = 0
                };
            }
        }

        public async Task<LearningPath> GenerateLearningPathAsync(StudentProfile profile)
        {
            var systemPrompt = @"Bạn là một chuyên gia tư vấn học tập có kinh nghiệm. Nhiệm vụ của bạn là tạo lộ trình học tập cá nhân hóa cho học sinh dựa trên thông tin của họ.

Hãy trả lời trong format JSON (chỉ JSON, không text khác):
{
  ""title"": ""Tiêu đề lộ trình"",
  ""overview"": ""Tổng quan về lộ trình"",
  ""phases"": [
    {
      ""phaseName"": ""Giai đoạn 1"",
      ""description"": ""Mô tả giai đoạn"",
      ""durationWeeks"": số_tuần,
      ""goals"": [
        {
          ""goal"": ""Mục tiêu"",
          ""measurable"": ""Cách đo lường"",
          ""priority"": ""High/Medium/Low""
        }
      ],
      ""activities"": [
        {
          ""activity"": ""Hoạt động học tập"",
          ""estimatedHours"": số_giờ,
          ""type"": ""Reading/Practice/Video/Discussion"",
          ""difficulty"": ""Easy/Medium/Hard""
        }
      ],
      ""focusArea"": ""Lĩnh vực trọng tâm""
    }
  ],
  ""keyRecommendations"": [""Khuyến nghị 1"", ""Khuyến nghị 2""],
  ""recommendedResources"": {
    ""SubjectName"": [
      {
        ""title"": ""Tên tài liệu"",
        ""type"": ""Video/Book/Website/Practice"",
        ""description"": ""Mô tả ngắn"",
        ""link"": ""URL hoặc gợi ý tìm kiếm""
      }
    ]
  },
  ""milestones"": [
    {
      ""title"": ""Cột mốc"",
      ""week"": tuần_số,
      ""description"": ""Mô tả"",
      ""successCriteria"": [""Tiêu chí 1"", ""Tiêu chí 2""]
    }
  ],
  ""motivationalMessage"": ""Lời động viên"",
  ""estimatedWeeks"": tổng_số_tuần
}

Nguyên tắc tạo lộ trình:
1. **Cá nhân hóa**: Dựa trên điểm mạnh/yếu, sở thích, phong cách học
2. **Thực tế**: Phù hợp với thời gian có sẵn
3. **Đo lường được**: Mục tiêu rõ ràng, cụ thể
4. **Từng bước**: Chia nhỏ thành các giai đoạn
5. **Động viên**: Tích cực, khích lệ

Lưu ý:
- Ưu tiên cải thiện điểm yếu trước
- Kết hợp sở thích vào hoạt động học
- Điều chỉnh theo phong cách học (Visual/Auditory/etc)
- Đặt mục tiêu SMART (Specific, Measurable, Achievable, Relevant, Time-bound)
- Tạo động lực bằng cách đặt các cột mốc nhỏ";

            var performanceText = string.Join("\n", profile.SubjectPerformances.Select(sp =>
                $"- {sp.SubjectName}: Điểm TB {sp.AverageScore}/10, Hoàn thành {sp.CompletedAssignments}/{sp.TotalAssignments} bài ({sp.PerformanceLevel})"));

            var userPrompt = $@"Hãy tạo lộ trình học tập cá nhân cho học sinh với thông tin sau:

**HỌC SINH**: {profile.StudentName}

**KẾT QUẢ HỌC TẬP**:
{performanceText}

**SỞ THÍCH**: {string.Join(", ", profile.Interests)}

**PHONG CÁCH HỌC**: {profile.LearningStyle}

**MỤC TIÊU**: {profile.Goal}

**THỜI GIAN CÓ SẴN**: {profile.AvailableHoursPerWeek} giờ/tuần

**ĐIỂM YẾU**: {string.Join(", ", profile.WeakAreas)}

**ĐIỂM MẠNH**: {string.Join(", ", profile.StrongAreas)}

Yêu cầu:
- Phân tích điểm mạnh/yếu để xác định hướng phát triển
- Tạo lộ trình từ 4-12 tuần (tùy mục tiêu)
- Chia thành 3-4 giai đoạn rõ ràng
- Mỗi giai đoạn có 2-4 mục tiêu cụ thể
- Đề xuất hoạt động phù hợp với phong cách học
- Cân đối giữa lý thuyết và thực hành
- Đặt cột mốc đo lường tiến độ
- Gợi ý tài liệu học tập phù hợp (sách, video, website)
- Động viên học sinh bằng lời nhắn tích cực

Lưu ý: Lộ trình phải thực tế, khả thi với thời gian và năng lực hiện tại của học sinh.";

            try
            {
                var messages = new List<ChatMessage>
        {
            new SystemChatMessage(systemPrompt),
            new UserChatMessage(userPrompt)
        };

                var completionOptions = new ChatCompletionOptions
                {
                    MaxOutputTokenCount = 3000,
                    Temperature = 0.7f // Balanced for personalization
                };

                var completion = await _chatClient.CompleteChatAsync(messages, completionOptions);
                var responseContent = completion.Value.Content[0].Text;

                var result = JsonSerializer.Deserialize<LearningPath>(
                    responseContent,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

                if (result != null)
                {
                    return result;
                }

                throw new Exception("Không thể parse kết quả từ AI");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OpenAI API Error: {ex.Message}");

                // Fallback response
                return new LearningPath
                {
                    Title = "Lộ trình học tập cá nhân",
                    Overview = "⚠️ Không thể kết nối với AI. Đây là lộ trình mẫu. Vui lòng thử lại sau.",
                    Phases = new List<LearningPhase>
            {
                new LearningPhase
                {
                    PhaseName = "Giai đoạn 1: Củng cố nền tảng",
                    Description = "Ôn tập và củng cố kiến thức cơ bản",
                    DurationWeeks = 4,
                    Goals = new List<LearningGoal>
                    {
                        new LearningGoal
                        {
                            Goal = "Nắm vững kiến thức cơ bản",
                            Measurable = "Đạt >70% trong các bài kiểm tra",
                            Priority = "High"
                        }
                    },
                    Activities = new List<StudyActivity>(),
                    FocusArea = "Nền tảng"
                }
            },
                    KeyRecommendations = new List<string> { "Vui lòng thử lại sau khi hệ thống AI khả dụng" },
                    RecommendedResources = new Dictionary<string, List<StudyResource>>(),
                    Milestones = new List<Milestone>(),
                    MotivationalMessage = "Hãy kiên trì và học tập đều đặn!",
                    EstimatedWeeks = 8
                };
            }
        }

        public async Task<LearningPathSuggestion> SuggestLearningPathAsync(
            string studentName,
            string subjectName,
            List<StudentPerformance> performances,
            string goal = "improve",
            int durationWeeks = 4)
        {
            var goalDescription = goal.ToLower() switch
            {
                "improve" => "cải thiện điểm số và nắm vững kiến thức",
                "master" => "làm chủ hoàn toàn môn học",
                "catchup" => "bắt kịp chương trình",
                "advance" => "học nâng cao và vượt trội",
                _ => "cải thiện kết quả học tập"
            };

            var performanceText = string.Join("\n", performances.Select(p =>
                $"- {p.AssignmentTitle} ({p.Topic}): {p.Score}/{p.MaxScore} điểm ({p.Score / p.MaxScore * 100:F1}%) - {p.CompletedDate:dd/MM/yyyy}"));

            var systemPrompt = @"Bạn là một chuyên gia tư vấn giáo dục và học tập cá nhân hóa. Nhiệm vụ của bạn là phân tích kết quả học tập của học sinh và đưa ra lộ trình học tập phù hợp, khả thi và hiệu quả.

Hãy trả lời trong format JSON (chỉ JSON, không text khác):
{
  ""title"": ""Tiêu đề lộ trình"",
  ""overview"": ""Tổng quan về lộ trình học tập"",
  ""analysis"": {
    ""averageScore"": điểm_trung_bình,
    ""currentLevel"": ""Beginner/Intermediate/Advanced"",
    ""learningStyle"": ""Phong cách học tập phù hợp"",
    ""topicsMastered"": [""Chủ đề đã nắm vững""],
    ""topicsNeedImprovement"": [""Chủ đề cần cải thiện""]
  },
  ""weeks"": [
    {
      ""weekNumber"": 1,
      ""theme"": ""Chủ đề tuần"",
      ""goals"": [""Mục tiêu 1"", ""Mục tiêu 2""],
      ""activities"": [
        {
          ""type"": ""Study/Practice/Review/Project"",
          ""title"": ""Tiêu đề hoạt động"",
          ""description"": ""Mô tả chi tiết"",
          ""estimatedMinutes"": phút,
          ""difficulty"": ""Easy/Medium/Hard""
        }
      ],
      ""assessment"": ""Cách đánh giá tiến độ""
    }
  ],
  ""strengthAreas"": [""Điểm mạnh 1""],
  ""improvementAreas"": [""Cần cải thiện 1""],
  ""milestones"": [
    {
      ""title"": ""Cột mốc quan trọng"",
      ""weekNumber"": số_tuần,
      ""description"": ""Mô tả"",
      ""successCriteria"": ""Tiêu chí hoàn thành""
    }
  ],
  ""recommendedResources"": [""Tài liệu/Video/Website gợi ý""],
  ""motivation"": ""Lời động viên và khích lệ""
}

Nguyên tắc thiết kế lộ trình:
1. **Phân tích chính xác**: Dựa trên kết quả thực tế
2. **Cá nhân hóa**: Phù hợp với năng lực và mục tiêu
3. **Từng bước**: Tăng dần độ khó, không quá áp lực
4. **Thực tế**: Thời gian học hợp lý (1-2 giờ/ngày)
5. **Động viên**: Khích lệ tinh thần, tạo động lực

Lưu ý:
- Ưu tiên chủ đề yếu nhưng không bỏ qua điểm mạnh
- Đa dạng hoạt động: Lý thuyết + Thực hành + Ôn tập
- Milestone giúp tracking tiến độ
- Khuyến khích tự học và tư duy";

            var userPrompt = $@"Hãy tạo lộ trình học tập cá nhân cho học sinh:

**HỌC SINH**: {studentName}
**MÔN HỌC**: {subjectName}
**MỤC TIÊU**: {goalDescription}
**THỜI GIAN**: {durationWeeks} tuần

**KẾT QUẢ HỌC TẬP GẦN ĐÂY**:
{performanceText}

Yêu cầu:
- Phân tích kết quả học tập chi tiết
- Xác định điểm mạnh và yếu
- Thiết kế lộ trình {durationWeeks} tuần phù hợp
- Mỗi tuần có chủ đề rõ ràng và hoạt động cụ thể
- Ước tính thời gian học hợp lý
- Đặt milestone để theo dõi tiến độ
- Động viên và tạo động lực học tập

Lưu ý: Lộ trình phải thực tế, khả thi và giúp học sinh đạt mục tiêu.";

            try
            {
                var messages = new List<ChatMessage>
        {
            new SystemChatMessage(systemPrompt),
            new UserChatMessage(userPrompt)
        };

                var completionOptions = new ChatCompletionOptions
                {
                    MaxOutputTokenCount = 3500,
                    Temperature = 0.7f
                };

                var completion = await _chatClient.CompleteChatAsync(messages, completionOptions);
                var responseContent = completion.Value.Content[0].Text;

                var result = JsonSerializer.Deserialize<LearningPathSuggestion>(
                    responseContent,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

                if (result != null)
                {
                    return result;
                }

                throw new Exception("Không thể parse kết quả từ AI");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OpenAI API Error: {ex.Message}");

                // Fallback response
                return new LearningPathSuggestion
                {
                    Title = $"Lộ trình học tập {subjectName} - {durationWeeks} tuần",
                    Overview = "⚠️ Không thể kết nối với AI để tạo lộ trình tự động. Vui lòng liên hệ giáo viên để được tư vấn.",
                    Analysis = new StudentAnalysis
                    {
                        AverageScore = performances.Any() ? performances.Average(p => p.Score / p.MaxScore * 100) : 0,
                        CurrentLevel = "Unknown",
                        LearningStyle = "Cần đánh giá",
                        TopicsMastered = new List<string>(),
                        TopicsNeedImprovement = new List<string>()
                    },
                    Weeks = new List<LearningWeek>(),
                    StrengthAreas = new List<string> { "Cần phân tích thêm" },
                    ImprovementAreas = new List<string> { "Cần phân tích thêm" },
                    Milestones = new List<Milestone>(),
                    RecommendedResources = new List<string>(),
                    Motivation = "Hãy liên hệ giáo viên để được hỗ trợ tạo lộ trình học tập phù hợp."
                };
            }
        }

        public async Task<DeadlineAlertSuggestion> AnalyzeDeadlinesAsync(
    string studentName,
    List<DeadlineInfo> upcomingDeadlines,
    StudentWorkload workload)
{
    var deadlinesText = string.Join("\n", upcomingDeadlines.Select(d =>
        $"- {d.Title} ({d.Subject} - {d.ClassName}): Hạn {d.DueDate:dd/MM HH:mm} ({(d.DueDate - DateTime.Now).TotalHours:F1} giờ nữa), Độ khó: {d.Difficulty}, Đã nộp: {(d.IsSubmitted ? "Có" : "Chưa")}"));

    var systemPrompt = @"Bạn là một AI assistant chuyên về quản lý thời gian và học tập. Nhiệm vụ của bạn là phân tích danh sách deadline của học sinh và đưa ra cảnh báo, ưu tiên, và lời khuyên phù hợp.

Hãy trả lời trong format JSON (chỉ JSON, không text khác):
{
  ""overallStatus"": ""Critical/Busy/Manageable/Light"",
  ""alertMessage"": ""Thông điệp cảnh báo tổng quan"",
  ""prioritizedDeadlines"": [
    {
      ""assignmentID"": id,
      ""title"": ""Tên bài tập"",
      ""subject"": ""Môn học"",
      ""dueDate"": ""datetime"",
      ""priority"": ""Critical/High/Medium/Low"",
      ""reason"": ""Lý do ưu tiên"",
      ""suggestedAction"": ""Hành động gợi ý"",
      ""estimatedHoursNeeded"": giờ_cần_thiết
    }
  ],
  ""recommendations"": [""Khuyến nghị 1"", ""Khuyến nghị 2""],
  ""timeManagementAdvice"": ""Lời khuyên quản lý thời gian"",
  ""needImmediateAction"": true/false
}

Tiêu chí đánh giá mức độ:
1. **Critical**: Có deadline trong 24h hoặc nhiều deadline trùng nhau
2. **Busy**: 3+ deadline trong tuần này
3. **Manageable**: 1-2 deadline, còn nhiều thời gian
4. **Light**: Ít deadline, thời gian rộng rãi

Nguyên tắc ưu tiên:
- Deadline càng gần → Priority càng cao
- Điểm số cao → Quan trọng hơn
- Độ khó cao → Cần làm sớm hơn
- Chưa nộp → Ưu tiên hơn đã nộp

Lưu ý:
- Đưa ra lời khuyên thực tế, khả thi
- Động viên tinh thần học sinh
- Gợi ý phân bổ thời gian hợp lý
- Cảnh báo rõ ràng nếu nguy cơ trễ hạn";

    var userPrompt = $@"Hãy phân tích deadline cho học sinh:

**HỌC SINH**: {studentName}

**DEADLINE SẮP TỚI**:
{deadlinesText}

**TÌNH TRẠNG HỌC TẬP**:
- Tổng bài chưa nộp: {workload.TotalPendingAssignments}
- Deadline ngày mai: {workload.AssignmentsDueTomorrow}
- Deadline tuần này: {workload.AssignmentsDueThisWeek}
- Điểm TB: {workload.AverageScore:F1}
- Nộp muộn liên tiếp: {workload.ConsecutiveLateSubmissions} lần

Yêu cầu:
- Đánh giá mức độ khẩn cấp tổng thể
- Sắp xếp ưu tiên deadline theo độ quan trọng
- Ước tính thời gian cần thiết cho mỗi bài
- Đưa ra khuyến nghị cụ thể
- Lời khuyên quản lý thời gian
- Xác định có cần hành động ngay không

Lưu ý: Phân tích phải thực tế, giúp học sinh tránh stress và quản lý thời gian hiệu quả.";

    try
    {
        var messages = new List<ChatMessage>
        {
            new SystemChatMessage(systemPrompt),
            new UserChatMessage(userPrompt)
        };

        var completionOptions = new ChatCompletionOptions
        {
            MaxOutputTokenCount = 2000,
            Temperature = 0.5f
        };

        var completion = await _chatClient.CompleteChatAsync(messages, completionOptions);
        var responseContent = completion.Value.Content[0].Text;

        var result = JsonSerializer.Deserialize<DeadlineAlertSuggestion>(
            responseContent,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        );

        if (result != null)
        {
            return result;
        }

        throw new Exception("Không thể parse kết quả từ AI");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"OpenAI API Error: {ex.Message}");

        // Fallback: Simple rule-based alert
        var criticalCount = upcomingDeadlines.Count(d => (d.DueDate - DateTime.Now).TotalHours <= 24);
        var status = criticalCount > 0 ? "Critical" : 
                    workload.AssignmentsDueThisWeek >= 3 ? "Busy" : 
                    "Manageable";

        return new DeadlineAlertSuggestion
        {
            OverallStatus = status,
            AlertMessage = "⚠️ Không thể kết nối AI. Đây là cảnh báo cơ bản dựa trên quy tắc.",
            PrioritizedDeadlines = upcomingDeadlines
                .OrderBy(d => d.DueDate)
                .Select(d => new PrioritizedDeadline
                {
                    AssignmentID = d.AssignmentID,
                    Title = d.Title,
                    Subject = d.Subject,
                    DueDate = d.DueDate,
                    Priority = (d.DueDate - DateTime.Now).TotalHours <= 24 ? "Critical" : "Medium",
                    Reason = "Sắp xếp theo thời gian",
                    SuggestedAction = "Hoàn thành ngay",
                    EstimatedHoursNeeded = 2
                })
                .ToList(),
            Recommendations = new List<string>
            {
                "Ưu tiên deadline gần nhất",
                "Phân chia thời gian hợp lý"
            },
            TimeManagementAdvice = "Vui lòng liên hệ giáo viên nếu cần hỗ trợ.",
            NeedImmediateAction = criticalCount > 0
        };
    }
}
    }
}
