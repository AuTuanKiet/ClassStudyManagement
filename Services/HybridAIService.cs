namespace ClassStudyManagement.Services
{
    public class HybridAIService : IAIService
    {
        private readonly OpenAIService _openAIService;
        private readonly MockAIService _mockService;
        private readonly ILogger<HybridAIService> _logger;

        public HybridAIService(
            IConfiguration configuration,
            ILogger<HybridAIService> logger)
        {
            _openAIService = new OpenAIService(configuration);
            _mockService = new MockAIService();
            _logger = logger;
        }

        public async Task<List<AssignmentSuggestion>> SuggestAssignmentsAsync(
            string subjectName, 
            string? subjectDescription = null, 
            int count = 5)
        {
            try
            {
                // Thử dùng OpenAI trước
                return await _openAIService.SuggestAssignmentsAsync(
                    subjectName, subjectDescription, count);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"OpenAI failed, using mock service: {ex.Message}");
                // Fallback về Mock nếu OpenAI fail
                return await _mockService.SuggestAssignmentsAsync(
                    subjectName, subjectDescription, count);
            }
        }

        public async Task<List<Question>> GenerateQuestionsAsync(
            string topic, 
            string difficulty, 
            int count = 10)
        {
            try
            {
                return await _openAIService.GenerateQuestionsAsync(topic, difficulty, count);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"OpenAI failed, using mock service: {ex.Message}");
                return await _mockService.GenerateQuestionsAsync(topic, difficulty, count);
            }
        }

        public async Task<string> GenerateAssignmentDescriptionAsync(
            string title, 
            string subjectName, 
            string level = "intermediate")
        {
            try
            {
                return await _openAIService.GenerateAssignmentDescriptionAsync(
                    title, subjectName, level);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"OpenAI failed, using mock service: {ex.Message}");
                return await _mockService.GenerateAssignmentDescriptionAsync(
                    title, subjectName, level);
            }
        }
    }
}
