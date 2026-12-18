# Content data model

Entities live in `Models/Content.cs`; table setup is in `Data/ApplicationDbContext.cs`.

```mermaid
erDiagram
    Country }o--o{ Lesson : "LessonCountry"
    Lesson ||--o{ LessonCard : has
    Lesson ||--o{ Question : "has (null LessonId = general pool)"
    Question ||--o{ AnswerOption : "4 for MultipleChoice"
    ApplicationUser ||--o{ UserLessonProgress : tracks
    Lesson ||--o{ UserLessonProgress : ""
    ApplicationUser ||--o{ ActiveQuiz : "is taking"
    Lesson ||--o{ ActiveQuiz : ""
    ApplicationUser ||--o{ QuizAttempt : takes
    Lesson ||--o{ QuizAttempt : ""

    Country {
        int Id PK "ISO numeric as int"
        string IsoNumeric "world-atlas feature id"
        string IsoAlpha2
        string NameEn
        string NameBg
    }
    Lesson {
        int Id PK
        string Slug UK
        int WorldWeight "1-100"
        int EstimatedMinutes
        Era Era
        bool IsPublished
        string TitleEn
        string TitleBg
        string SummaryEn
        string SummaryBg
        string Sources "admin only"
    }
    LessonCard {
        int Id PK
        int LessonId FK
        int Order
        CardType Type
        string ImageUrl
        string BodyEn
        string BodyBg
    }
    Question {
        int Id PK
        int LessonId FK "nullable"
        QuestionType Type
        bool UseInQuiz
        bool UseInDuel
        int CorrectYear
        string TextEn
        string TextBg
    }
    AnswerOption {
        int Id PK
        int QuestionId FK
        bool IsCorrect
        string TextEn
        string TextBg
    }
    UserLessonProgress {
        string UserId PK
        int LessonId PK
        int LastCardIndex
        datetime CompletedAt
        int BestGrade
        bool PerfectAwarded
        bool LessonCompletedSinceLastQuiz
    }
    ActiveQuiz {
        string UserId PK
        int LessonId PK
        json QuestionIds "in the order asked"
        int Answered "concurrency token"
        int Mistakes
    }
    QuizAttempt {
        int Id PK
        string UserId FK
        int LessonId FK
        int Grade
        int Mistakes
        datetime TakenAt
    }
```

## Translated text

Every translatable field is a column pair: `XxxEn` (required) and `XxxBg` (optional). Each entity has a read-only `Xxx` property that returns the right one for the current UI culture, falling back to English:

```csharp
public string Title => Localized.Pick(TitleEn, TitleBg);   // Models/ApplicationUser.cs: Localized
```

- In views, show `lesson.Title`. In the admin editor, bind `TitleEn` and `TitleBg` directly.
- Adding a translatable field: add both columns, add the `Pick` property, make a migration.
- Why columns and not a translation table per entity: there are exactly two languages, and the admin editor shows them side by side. This keeps queries and forms simple. If a third language is ever needed, switch to translation tables then.

## Countries

All 235 countries in `wwwroot/lib/world-atlas/countries-50m.json` that have an ISO numeric id are seeded by the migration. `Country.IsoNumeric` equals the map feature's `id`, so the map can join on it directly.

The seed file `Data/Seed/CountrySeed.cs` is generated. Don't edit it by hand; rerun `python tools/generate_country_seed.py` (Windows 10 1903+, uses the OS ICU for ISO codes and CLDR names) and add a migration.

Map features with no ISO id (Kosovo, N. Cyprus, Somaliland, Indian Ocean Ter., Siachen Glacier) are not seeded. Lessons about them should list the present-day country that has the id (e.g. Serbia for Kosovo) until the map gets custom ids.

## Rules the database doesn't enforce

These are checked in code (admin editor validation, quiz service):

- A multiple-choice question has exactly 4 options, exactly 1 correct (`Question.MultipleChoiceOptionCount`).
- A Year question has `CorrectYear` and no options.
- `UserLessonProgress.LessonCompletedSinceLastQuiz` must be true to start a quiz, and is set false when the quiz is submitted (retake rule).

## Dev sample lesson

In Development, startup adds one published lesson, "The Fall of the Berlin Wall" (4 cards, 5 questions, 4 countries), if it isn't there yet. See `Data/Seed/DevContentSeeder.cs`. It's not seeded in production.
