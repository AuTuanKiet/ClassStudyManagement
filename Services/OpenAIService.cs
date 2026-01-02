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
    }
}
