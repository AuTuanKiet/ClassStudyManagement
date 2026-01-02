using Microsoft.Extensions.Caching.Memory;

namespace ClassStudyManagement.Services
{
    public class CachedAIService : IAIService
    {
        private readonly OpenAIService _openAIService;
        private readonly IMemoryCache _cache;
        private readonly TimeSpan _cacheExpiration = TimeSpan.FromHours(24);

        public CachedAIService(IConfiguration configuration, IMemoryCache cache)
        {
            _openAIService = new OpenAIService(configuration);
            _cache = cache;
        }

        public async Task<List<AssignmentSuggestion>> SuggestAssignmentsAsync(
            string subjectName,
            string? subjectDescription = null,
            int count = 5)
        {
            var cacheKey = $"ai_suggest_{subjectName}_{count}";

            if (_cache.TryGetValue(cacheKey, out List<AssignmentSuggestion>? cachedSuggestions))
            {
                return cachedSuggestions!;
            }

            var suggestions = await _openAIService.SuggestAssignmentsAsync(
                subjectName, subjectDescription, count);

            _cache.Set(cacheKey, suggestions, _cacheExpiration);
            return suggestions;
        }

        public async Task<List<Question>> GenerateQuestionsAsync(
            string topic,
            string difficulty,
            int count = 10)
        {
            var cacheKey = $"ai_questions_{topic}_{difficulty}_{count}";

            if (_cache.TryGetValue(cacheKey, out List<Question>? cachedQuestions))
            {
                return cachedQuestions!;
            }

            var questions = await _openAIService.GenerateQuestionsAsync(topic, difficulty, count);

            _cache.Set(cacheKey, questions, _cacheExpiration);
            return questions;
        }

        public async Task<string> GenerateAssignmentDescriptionAsync(
            string title,
            string subjectName,
            string level = "intermediate")
        {
            var cacheKey = $"ai_description_{title}_{subjectName}_{level}";

            if (_cache.TryGetValue(cacheKey, out string? cachedDescription))
            {
                return cachedDescription!;
            }

            var description = await _openAIService.GenerateAssignmentDescriptionAsync(
                title, subjectName, level);

            _cache.Set(cacheKey, description, _cacheExpiration);
            return description;
        }
    }
}
