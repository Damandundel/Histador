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

    public record LessonPlayViewModel(Lesson Lesson, bool IsRandom, bool IsPreview = false);
}
