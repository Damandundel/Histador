using System.ComponentModel.DataAnnotations;
using Histador.Models;

namespace Histador.ViewModels
{
    public class LessonForm
    {
        public int Id { get; set; }

        [Required, StringLength(200), Display(Name = "Title (EN)")] public string TitleEn { get; set; } = "";
        [StringLength(200), Display(Name = "Title (BG)")] public string? TitleBg { get; set; }
        [Required, StringLength(1000), Display(Name = "Summary (EN)")] public string SummaryEn { get; set; } = "";
        [StringLength(1000), Display(Name = "Summary (BG)")] public string? SummaryBg { get; set; }

        [StringLength(100), RegularExpression("^[a-z0-9-]*$", ErrorMessage = "Use lowercase letters, digits and dashes.")]
        [Display(Name = "Slug (leave empty to generate from the title)")]
        public string? Slug { get; set; }

        [Range(Lesson.MinWorldWeight, Lesson.MaxWorldWeight), Display(Name = "World weight (1–100)")] public int WorldWeight { get; set; } = 10;
        [Range(1, 60), Display(Name = "Estimated minutes")] public int EstimatedMinutes { get; set; } = 5;
        public Era Era { get; set; }
        [Display(Name = "Published")] public bool IsPublished { get; set; }
        [StringLength(4000), Display(Name = "Sources (admin only)")] public string? Sources { get; set; }
        public List<int> CountryIds { get; set; } = [];
    }

    public record LessonEditPage(LessonForm Form, IReadOnlyList<Country> AllCountries, Lesson? Lesson, IReadOnlyList<string> PublishProblems);

    public record AdminLessonListPage(IReadOnlyList<Lesson> Lessons, string? Search, string? Status);

    public class CardForm
    {
        public int Id { get; set; }
        public int LessonId { get; set; }
        public CardType Type { get; set; }
        [Url, StringLength(500), Display(Name = "Image URL")] public string? ImageUrl { get; set; }
        [Required, Display(Name = "Body (EN, markdown)")] public string BodyEn { get; set; } = "";
        [Display(Name = "Body (BG, markdown)")] public string? BodyBg { get; set; }
    }

    public class QuestionForm
    {
        public int Id { get; set; }
        public int? LessonId { get; set; }
        public QuestionType Type { get; set; }
        [Required, StringLength(500), Display(Name = "Question (EN)")] public string TextEn { get; set; } = "";
        [StringLength(500), Display(Name = "Question (BG)")] public string? TextBg { get; set; }
        [Display(Name = "Use in quiz")] public bool UseInQuiz { get; set; } = true;
        [Display(Name = "Use in duels")] public bool UseInDuel { get; set; } = true;
        [Range(-5000, 2100), Display(Name = "Correct year (negative = BC)")] public int? CorrectYear { get; set; }
        public List<OptionForm> Options { get; set; } = Enumerable.Range(0, Question.MultipleChoiceOptionCount).Select(_ => new OptionForm()).ToList();
        public int CorrectIndex { get; set; }
    }

    public class OptionForm
    {
        [StringLength(200)] public string? TextEn { get; set; }
        [StringLength(200)] public string? TextBg { get; set; }
    }

    public record QuestionEditPage(QuestionForm Form, Lesson? Lesson);
}
