using System.Net;
using Histador.Data;
using Histador.Models;
using Histador.Services;
using Histador.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace Histador.Tests.Lessons;

public class QuizServiceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ApplicationDbContext _db;
    private readonly QuizService _quizzes;
    private readonly Lesson _lesson = QuizData.LessonWith5Questions();

    public QuizServiceTests()
    {
        _connection.Open();
        _db = NewContext();
        _db.Database.EnsureCreated();
        _db.Users.Add(new ApplicationUser { Id = "u1", UserName = "u1", DisplayName = "Player1" });
        _db.Lessons.Add(_lesson);
        _db.SaveChanges();
        _quizzes = new QuizService(_db, NewProgress(_db));
    }

    private static ProgressService NewProgress(ApplicationDbContext db) => new(db, new MemoryCache(new MemoryCacheOptions()));

    private ApplicationDbContext NewContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private async Task CompleteLessonAsync()
    {
        var service = new LessonProgressService(_db);
        await service.SaveCardAsync("u1", _lesson.Id, _lesson.Cards.Count - 1);
        Assert.True(await service.CompleteAsync("u1", _lesson.Id));
    }

    /// <summary>Takes the whole quiz with this many mistakes and returns the attempt id.</summary>
    private async Task<int> TakeQuizAsync(int mistakes)
    {
        await CompleteLessonAsync();
        for (var i = 0; ; i++)
        {
            var current = (await _quizzes.GetCurrentAsync("u1", _lesson.Id))!;
            var feedback = (await AnswerAsync(current.Question, correct: i >= mistakes))!;
            Assert.Equal(i >= mistakes, feedback.Correct);
            if (feedback.AttemptId is int id)
                return id;
        }
    }

    private Task<ViewModels.QuizFeedbackViewModel?> AnswerAsync(Question q, bool correct) => q.Type == QuestionType.Year
        ? _quizzes.AnswerAsync("u1", _lesson.Id, q.Id, null, q.CorrectYear + (correct ? 0 : 50))
        : _quizzes.AnswerAsync("u1", _lesson.Id, q.Id, q.Options.First(o => o.IsCorrect == correct).Id, null);

    private UserLessonProgress Progress => _db.UserLessonProgress.Single();
    private int HintPoints => _db.Users.Single().HintPoints;

    [Theory]
    [InlineData(1989, true)]
    [InlineData(1987, true)]
    [InlineData(1991, true)]
    [InlineData(1986, false)]
    [InlineData(1992, false)]
    [InlineData(int.MinValue, false)]
    [InlineData(null, false)]
    public void Year_answers_count_within_two_years(int? answer, bool expected) =>
        Assert.Equal(expected, QuizService.IsCorrect(new Question { Type = QuestionType.Year, CorrectYear = 1989 }, null, answer));

    [Theory]
    [InlineData(3, 5, 60)]
    [InlineData(2, 3, 66)]
    [InlineData(5, 5, 100)]
    [InlineData(0, 5, 0)]
    [InlineData(599, 1000, 59)] // rounds down: 59.9% isn't a pass
    public void Grade_is_the_percent_correct_rounded_down(int correct, int total, int expected) =>
        Assert.Equal(expected, QuizService.Grade(correct, total));

    [Theory]
    [InlineData(59, false)]
    [InlineData(60, true)]
    public void Sixty_percent_is_the_pass_mark(int grade, bool passed) =>
        Assert.Equal(passed, new ViewModels.QuizResultViewModel(new QuizAttempt { Grade = grade }, "t", false, null, 0).Passed);

    [Fact]
    public async Task The_best_grade_is_kept_after_a_worse_retake()
    {
        await TakeQuizAsync(mistakes: 1);
        var retake = await TakeQuizAsync(mistakes: 3);

        Assert.Equal(80, Progress.BestGrade);
        var result = (await _quizzes.GetResultAsync("u1", retake))!;
        Assert.Equal((40, 80, false), (result.Attempt.Grade, result.PreviousBest, result.Passed));
    }

    [Fact]
    public async Task Only_the_first_perfect_score_earns_a_hint_point()
    {
        Assert.False((await _quizzes.GetResultAsync("u1", await TakeQuizAsync(mistakes: 1)))!.EarnedHintPoint);
        Assert.Equal(0, HintPoints);
        Assert.True((await _quizzes.GetResultAsync("u1", await TakeQuizAsync(mistakes: 0)))!.EarnedHintPoint);
        Assert.Equal(1, HintPoints);
        Assert.False((await _quizzes.GetResultAsync("u1", await TakeQuizAsync(mistakes: 0)))!.EarnedHintPoint);
        Assert.Equal(1, HintPoints);
    }

    [Fact]
    public async Task The_quiz_is_locked_until_the_lesson_is_completed_again()
    {
        Assert.Null(await _quizzes.GetCurrentAsync("u1", _lesson.Id));
        await TakeQuizAsync(mistakes: 5);
        Assert.Null(await _quizzes.GetCurrentAsync("u1", _lesson.Id));
        await CompleteLessonAsync();
        Assert.NotNull(await _quizzes.GetCurrentAsync("u1", _lesson.Id));
    }

    [Fact]
    public async Task A_refresh_stays_on_the_question_and_an_answer_counts_once()
    {
        await CompleteLessonAsync();
        var first = (await _quizzes.GetCurrentAsync("u1", _lesson.Id))!;
        Assert.Equal(first.Question.Id, (await _quizzes.GetCurrentAsync("u1", _lesson.Id))!.Question.Id);

        Assert.NotNull(await AnswerAsync(first.Question, correct: false));
        Assert.Null(await AnswerAsync(first.Question, correct: true)); // knows the answer now, too late

        var quiz = _db.ActiveQuizzes.Single();
        Assert.Equal((1, 1), (quiz.Answered, quiz.Mistakes));
    }

    [Fact]
    public async Task Two_identical_answers_at_the_same_moment_count_once()
    {
        await CompleteLessonAsync();
        var question = (await _quizzes.GetCurrentAsync("u1", _lesson.Id))!.Question; // _db now tracks Answered = 0

        await using var otherDb = NewContext();
        var other = new QuizService(otherDb, NewProgress(otherDb));
        Assert.NotNull(await other.AnswerAsync("u1", _lesson.Id, question.Id,
            question.Options.FirstOrDefault(o => o.IsCorrect)?.Id, question.CorrectYear));

        Assert.Null(await AnswerAsync(question, correct: true));
        Assert.Equal(1, otherDb.ActiveQuizzes.AsNoTracking().Single().Answered);
    }

    [Fact]
    public async Task Deleting_the_current_question_restarts_the_quiz()
    {
        await CompleteLessonAsync();
        var current = (await _quizzes.GetCurrentAsync("u1", _lesson.Id))!;
        await _db.Questions.Where(q => q.Id == current.Question.Id).ExecuteDeleteAsync();

        var restarted = (await _quizzes.GetCurrentAsync("u1", _lesson.Id))!;

        Assert.Equal((1, 4), (restarted.Number, restarted.Total));
    }
}

public static class QuizData
{
    public static Lesson LessonWith5Questions() => new()
    {
        Slug = "quiz-" + Guid.NewGuid().ToString("N"), TitleEn = "Quiz lesson", SummaryEn = "s", WorldWeight = 10, EstimatedMinutes = 5, IsPublished = true,
        Cards = [new() { BodyEn = "It fell in 1989." }, new() { Order = 1, BodyEn = "b" }],
        Questions =
        [
            new() { Type = QuestionType.Year, CorrectYear = 1989, TextEn = "When?" },
            .. Enumerable.Range(0, 4).Select(n => new Question
            {
                TextEn = $"Q{n}", Options = Enumerable.Range(0, 4).Select(i => new AnswerOption { TextEn = $"o{i}", IsCorrect = i == 0 }).ToList(),
            }),
            new() { TextEn = "Duel only", UseInQuiz = false },
        ],
    };
}

public class QuizPagesTests(HistadorAppFactory app) : IClassFixture<HistadorAppFactory>
{
    [Fact]
    public async Task A_player_goes_from_lesson_to_result_over_http()
    {
        var lesson = QuizData.LessonWith5Questions();
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Users.Add(new ApplicationUser { Id = "quiz-player", UserName = "qp", DisplayName = "QuizPlayer" });
            lesson.Countries = [db.Countries.Single(c => c.Id == 100)];
            db.Lessons.Add(lesson);
            await db.SaveChangesAsync();
        }
        var client = app.CreateClient(new() { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, "quiz-player");
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Player");
        var quizUrl = $"/Quiz/{lesson.Id}";

        Assert.Contains("Level 0", await client.GetStringAsync("/Map"));

        // Locked until the lesson is done.
        Assert.Equal($"/Lessons/Play/{lesson.Id}", (await client.GetAsync(quizUrl)).Headers.Location!.OriginalString);

        async Task<HttpStatusCode> PostAsync(string url, Dictionary<string, string> fields) =>
            (await client.SubmitAsync("/Feedback", fields, url)).StatusCode;
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync($"/Lessons/SaveCard/{lesson.Id}", new() { ["cardIndex"] = "1" }));
        Assert.Equal(HttpStatusCode.NoContent, await PostAsync($"/Lessons/Complete/{lesson.Id}", []));

        var html = "";
        for (var i = 0; i < 5; i++)
        {
            var page = await client.GetStringAsync(quizUrl);
            var question = lesson.Questions.Single(q => page.Contains($"name=\"questionId\" value=\"{q.Id}\""));
            Assert.DoesNotContain("1989", page); // the answer isn't in the page
            Assert.DoesNotContain("IsCorrect", page, StringComparison.OrdinalIgnoreCase);
            var fields = new Dictionary<string, string> { ["questionId"] = question.Id.ToString() };
            if (question.Type == QuestionType.Year) fields["year"] = "1989";
            else fields["optionId"] = question.Options.Single(o => o.IsCorrect).Id.ToString();
            var answered = await client.SubmitAsync(quizUrl, fields);
            html = await answered.Content.ReadAsStringAsync();
            Assert.Contains("Correct!", html);
            if (question.Type == QuestionType.Year) Assert.Contains("It fell in 1989.", html);
        }

        var resultUrl = System.Text.RegularExpressions.Regex.Match(html, "/Quiz/Result/\\d+").Value;
        var result = await client.GetStringAsync(resultUrl);
        Assert.Contains("100%", result);
        Assert.Contains("hint point", result);
        Assert.Contains("of the world", result);

        // The map and profile pick it up at once (this is the only published lesson).
        Assert.Contains("Level 100", await client.GetStringAsync("/Map"));
        Assert.Contains("Level 100", await client.GetStringAsync("/Profile"));
        Assert.Equal("{\"100\":100}", await client.GetStringAsync("/api/progress/countries"));

        // Someone else's result is private.
        client.DefaultRequestHeaders.Remove(TestAuthHandler.UserHeader);
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, "somebody-else");
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(resultUrl)).StatusCode);
    }
}
