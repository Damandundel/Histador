namespace Histador.Models
{
    // Translatable text is stored as En/Bg column pairs and read through Localized.Pick (see docs/data-model.md).

    public class Country
    {
        /// <summary>The ISO numeric code as an int; also the primary key so seed ids are stable.</summary>
        public int Id { get; set; }

        /// <summary>Exactly the id used by world-atlas map features, zero-padded ("036").</summary>
        public string IsoNumeric { get; set; } = string.Empty;

        public string IsoAlpha2 { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string NameBg { get; set; } = string.Empty;

        public string Name => Localized.Pick(NameEn, NameBg);
    }

    public enum Era { Ancient, Medieval, EarlyModern, Modern, Contemporary }

    public static class LessonText
    {
        public static string EraName(Era era) => era switch
        {
            Era.Ancient => "Ancient",
            Era.Medieval => "Medieval",
            Era.EarlyModern => "Early modern",
            Era.Modern => "Modern",
            _ => "Contemporary",
        };
    }

    public class Lesson
    {
        public const int MinWorldWeight = 1;
        public const int MaxWorldWeight = 100;

        public int Id { get; set; }
        public string Slug { get; set; } = string.Empty;

        /// <summary>1–100. WWII ≈ 100, a small country's lesson ≈ 5–15. Drives map %.</summary>
        public int WorldWeight { get; set; }

        public int EstimatedMinutes { get; set; }
        public Era Era { get; set; }
        public bool IsPublished { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string TitleEn { get; set; } = string.Empty;
        public string? TitleBg { get; set; }
        public string SummaryEn { get; set; } = string.Empty;
        public string? SummaryBg { get; set; }

        /// <summary>Admin-only fact-check notes; never shown to players.</summary>
        public string? Sources { get; set; }

        public List<Country> Countries { get; set; } = [];
        public List<LessonCard> Cards { get; set; } = [];
        public List<Question> Questions { get; set; } = [];

        public string Title => Localized.Pick(TitleEn, TitleBg);
        public string Summary => Localized.Pick(SummaryEn, SummaryBg);
    }

    public enum CardType { Text, FunFact, Image }

    public class LessonCard
    {
        public int Id { get; set; }
        public int LessonId { get; set; }
        public int Order { get; set; }
        public CardType Type { get; set; }
        public string? ImageUrl { get; set; }

        /// <summary>Markdown allowed.</summary>
        public string BodyEn { get; set; } = string.Empty;
        public string? BodyBg { get; set; }

        public string Body => Localized.Pick(BodyEn, BodyBg);
    }

    public enum QuestionType { MultipleChoice, Year }

    public class Question
    {
        public const int MultipleChoiceOptionCount = 4;

        public int Id { get; set; }

        /// <summary>Null = "general pool" question, usable in duels between players with no shared lessons.</summary>
        public int? LessonId { get; set; }

        public QuestionType Type { get; set; }
        public bool UseInQuiz { get; set; } = true;
        public bool UseInDuel { get; set; } = true;

        /// <summary>Only for Year questions.</summary>
        public int? CorrectYear { get; set; }

        public string TextEn { get; set; } = string.Empty;
        public string? TextBg { get; set; }

        public List<AnswerOption> Options { get; set; } = [];

        public string Text => Localized.Pick(TextEn, TextBg);
    }

    public class AnswerOption
    {
        public int Id { get; set; }
        public int QuestionId { get; set; }
        public bool IsCorrect { get; set; }
        public string TextEn { get; set; } = string.Empty;
        public string? TextBg { get; set; }

        public string Text => Localized.Pick(TextEn, TextBg);
    }

    public class UserLessonProgress
    {
        /// <summary>Minimum quiz grade (%) that counts as passed and reveals the map.</summary>
        public const int PassMark = 60;

        public string UserId { get; set; } = string.Empty;
        public int LessonId { get; set; }
        public int LastCardIndex { get; set; }
        public DateTime? CompletedAt { get; set; }

        /// <summary>0–100; null until the first quiz.</summary>
        public int? BestGrade { get; set; }

        /// <summary>The perfect-quiz hint point is given once per lesson.</summary>
        public bool PerfectAwarded { get; set; }

        /// <summary>Retake rule: the quiz is only available after (re)completing the lesson.</summary>
        public bool LessonCompletedSinceLastQuiz { get; set; }

        public Lesson? Lesson { get; set; }
    }

    /// <summary>A quiz in progress. Kept on the server so a refresh can't reset it or reveal answers; deleted when finished.</summary>
    public class ActiveQuiz
    {
        public string UserId { get; set; } = string.Empty;
        public int LessonId { get; set; }

        /// <summary>In the order they're asked.</summary>
        public List<int> QuestionIds { get; set; } = [];

        /// <summary>Also the concurrency token, so a double click can't count an answer twice.</summary>
        public int Answered { get; set; }

        public int Mistakes { get; set; }

        public int CurrentQuestionId => QuestionIds[Answered];
    }

    public class QuizAttempt
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int LessonId { get; set; }
        public int Grade { get; set; }
        public int Mistakes { get; set; }
        public DateTime TakenAt { get; set; } = DateTime.UtcNow;
    }
}
