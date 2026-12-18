using Histador.Data;
using Histador.Models;
using Histador.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Histador.Tests.Lessons;

public class LessonProgressServiceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ApplicationDbContext _db;
    private readonly LessonProgressService _progress;
    private readonly Lesson _lesson = new()
    {
        Slug = "rome", TitleEn = "Rome", SummaryEn = "s", WorldWeight = 10, EstimatedMinutes = 5, IsPublished = true,
        Cards = Enumerable.Range(0, 3).Select(i => new LessonCard { Order = i, BodyEn = $"c{i}" }).ToList(),
    };

    public LessonProgressServiceTests()
    {
        _connection.Open();
        _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _db.Users.Add(new ApplicationUser { Id = "u1", UserName = "u1", DisplayName = "Player1" });
        _db.Lessons.Add(_lesson);
        _db.SaveChanges();
        _progress = new LessonProgressService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task Saves_the_card_and_starting_over_keeps_the_best_grade()
    {
        Assert.True(await _progress.SaveCardAsync("u1", _lesson.Id, 2));
        var saved = (await _progress.FindAsync("u1", _lesson.Id))!;
        Assert.Equal(2, saved.LastCardIndex);
        saved.BestGrade = 80;

        Assert.True(await _progress.SaveCardAsync("u1", _lesson.Id, 0));

        Assert.Equal((0, 80), (saved.LastCardIndex, saved.BestGrade));
    }

    [Fact]
    public async Task Completing_needs_the_last_card()
    {
        await _progress.SaveCardAsync("u1", _lesson.Id, 1);
        Assert.False(await _progress.CompleteAsync("u1", _lesson.Id));

        await _progress.SaveCardAsync("u1", _lesson.Id, 2);
        Assert.True(await _progress.CompleteAsync("u1", _lesson.Id));

        var saved = (await _progress.FindAsync("u1", _lesson.Id))!;
        Assert.True(saved.LessonCompletedSinceLastQuiz);
        Assert.NotNull(saved.CompletedAt);
    }

    [Fact]
    public async Task Rejects_cards_that_do_not_exist_and_drafts()
    {
        Assert.False(await _progress.SaveCardAsync("u1", _lesson.Id, 3));
        Assert.False(await _progress.SaveCardAsync("u1", _lesson.Id, -1));
        _lesson.IsPublished = false;
        await _db.SaveChangesAsync();
        Assert.False(await _progress.SaveCardAsync("u1", _lesson.Id, 0));
        Assert.False(await _progress.CompleteAsync("u1", _lesson.Id));
    }

    [Fact]
    public void Markdown_is_rendered_but_raw_html_is_escaped()
    {
        var html = MarkdownText.ToHtml("**bold** <script>x</script>").ToString()!;
        Assert.Contains("<strong>bold</strong>", html);
        Assert.DoesNotContain("<script>", html);
    }
}
