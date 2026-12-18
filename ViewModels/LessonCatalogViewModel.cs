using Histador.Models;

namespace Histador.ViewModels
{
    public enum LessonStatus { NotStarted, InProgress, Passed, Failed }

    public record LessonListItem(Lesson Lesson, UserLessonProgress? Progress)
    {
        public LessonStatus Status => Progress switch
        {
            null => LessonStatus.NotStarted,
            { BestGrade: null } => LessonStatus.InProgress,
            { BestGrade: var grade } when grade >= UserLessonProgress.PassMark => LessonStatus.Passed,
            _ => LessonStatus.Failed,
        };

        public string StatusLabel => Status switch
        {
            LessonStatus.InProgress => "In progress",
            LessonStatus.Passed => $"Passed · {Progress!.BestGrade}%",
            LessonStatus.Failed => $"Failed · {Progress!.BestGrade}%",
            _ => "Not started",
        };
    }

    public record LessonCatalogViewModel(
        IReadOnlyList<LessonListItem> Lessons,
        IReadOnlyList<Country> Countries,
        Era? Era,
        int? CountryId,
        string? Search);

    public record LessonPlayViewModel(Lesson Lesson, bool IsRandom, bool IsPreview, UserLessonProgress? Progress)
    {
        public bool QuizReady => Progress?.LessonCompletedSinceLastQuiz == true;

        /// <summary>Clamped, because an admin may have deleted cards since the player left.</summary>
        public int ResumeIndex => Math.Clamp(Progress?.LastCardIndex ?? 0, 0, Math.Max(0, Lesson.Cards.Count - 1));
    }
}
