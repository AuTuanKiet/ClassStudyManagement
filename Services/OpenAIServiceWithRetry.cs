using Polly;
using Polly.Retry;

namespace ClassStudyManagement.Services
{
    public class OpenAIServiceWithRetry : OpenAIService
    {
        private readonly AsyncRetryPolicy _retryPolicy;

        public OpenAIServiceWithRetry(IConfiguration configuration) : base(configuration)
        {
            // Retry 3 lần với delay tăng dần
            _retryPolicy = Policy
                .Handle<Exception>()
                .WaitAndRetryAsync(
                    3,
                    retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    onRetry: (exception, timeSpan, retryCount, context) =>
                    {
                        Console.WriteLine($"Retry {retryCount} after {timeSpan.TotalSeconds}s due to: {exception.Message}");
                    }
                );
        }

        public new async Task<List<AssignmentSuggestion>> SuggestAssignmentsAsync(
            string subjectName,
            string? subjectDescription = null,
            int count = 5)
        {
            return await _retryPolicy.ExecuteAsync(async () =>
                await base.SuggestAssignmentsAsync(subjectName, subjectDescription, count)
            );
        }

        public new async Task<List<Question>> GenerateQuestionsAsync(
            string topic,
            string difficulty,
            int count = 10)
        {
            return await _retryPolicy.ExecuteAsync(async () =>
                await base.GenerateQuestionsAsync(topic, difficulty, count)
            );
        }
    }
}
