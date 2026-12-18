using Histador.Models;

namespace Histador.Services
{
    public static class LessonPublishRules
    {
        public const int MinCards = 3;
        public const int MinQuizQuestions = 5;

        /// <summary>Why the lesson can't be published yet; empty when it can. Needs Countries, Cards and Questions.Options loaded.</summary>
        public static IReadOnlyList<string> Problems(Lesson lesson)
        {
            var problems = new List<string>();
            if (lesson.Cards.Count < MinCards)
                problems.Add($"Needs at least {MinCards} cards (has {lesson.Cards.Count}).");
            var quizQuestions = lesson.Questions.Count(q => q.UseInQuiz);
            if (quizQuestions < MinQuizQuestions)
                problems.Add($"Needs at least {MinQuizQuestions} quiz questions (has {quizQuestions}).");
            if (lesson.Countries.Count == 0)
                problems.Add("Needs at least 1 country.");

            static bool Missing(string? text) => string.IsNullOrWhiteSpace(text);
            if (Missing(lesson.TitleBg) || Missing(lesson.SummaryBg))
                problems.Add("Bulgarian title and summary are missing.");
            var cardsMissingBg = lesson.Cards.OrderBy(c => c.Order).Select((c, i) => (c, i)).Where(x => Missing(x.c.BodyBg)).Select(x => x.i + 1).ToList();
            if (cardsMissingBg.Count > 0)
                problems.Add($"Bulgarian text is missing on card {string.Join(", ", cardsMissingBg)}.");
            var questionsMissingBg = lesson.Questions.Count(q => Missing(q.TextBg) || q.Options.Any(o => Missing(o.TextBg)));
            if (questionsMissingBg > 0)
                problems.Add($"Bulgarian text is missing on {questionsMissingBg} question(s).");
            return problems;
        }
    }
}
