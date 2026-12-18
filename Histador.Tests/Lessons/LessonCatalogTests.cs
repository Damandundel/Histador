using System.Net;
using Histador.Data;
using Histador.Models;
using Histador.Services;
using Histador.Tests.Support;
using Histador.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Histador.Tests.Lessons;

public class LessonCatalogServiceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ApplicationDbContext _db;
    private readonly LessonCatalogService _catalog;

    public LessonCatalogServiceTests()
    {
        _connection.Open();
        _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _db.Users.Add(new ApplicationUser { Id = "u1", UserName = "u1", DisplayName = "Player1" });
        _catalog = new LessonCatalogService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private Lesson AddLesson(string title, Era era, bool published = true, params int[] countryIds)
    {
        var lesson = new Lesson
        {
            Slug = title.ToLowerInvariant().Replace(' ', '-'), TitleEn = title, SummaryEn = $"About {title}",
            WorldWeight = 10, EstimatedMinutes = 5, Era = era, IsPublished = published,
            Countries = _db.Countries.Where(c => countryIds.Contains(c.Id)).ToList(),
        };
        _db.Lessons.Add(lesson);
        _db.SaveChanges();
        return lesson;
    }

    [Fact]
    public async Task Unpublished_lessons_never_appear_and_are_never_picked()
    {
        var published = AddLesson("Rome", Era.Ancient);
        AddLesson("Draft", Era.Ancient, published: false);

        var catalog = await _catalog.BuildAsync("u1", null, null, null);
        Assert.Equal([published.Id], catalog.Lessons.Select(l => l.Lesson.Id));

        var random = new Random(1);
        for (var i = 0; i < 50; i++)
            Assert.Equal(published.Id, await _catalog.PickRandomPublishedIdAsync(random));
    }

    [Fact]
    public async Task Random_can_return_every_published_lesson()
    {
        var ids = new[] { AddLesson("A", Era.Ancient).Id, AddLesson("B", Era.Modern).Id, AddLesson("C", Era.Medieval).Id };

        var random = new Random(42);
        var picked = new HashSet<int>();
        for (var i = 0; i < 200; i++)
            picked.Add((await _catalog.PickRandomPublishedIdAsync(random))!.Value);

        Assert.Equal(ids.Order(), picked.Order());
    }

    [Fact]
    public async Task Random_returns_null_when_nothing_is_published() =>
        Assert.Null(await _catalog.PickRandomPublishedIdAsync(new Random(1)));

    [Fact]
    public async Task Era_country_and_search_filters_combine()
    {
        var target = AddLesson("Bulgarian Revival", Era.Modern, true, 100);
        AddLesson("Bulgarian Khans", Era.Medieval, true, 100);      // wrong era
        AddLesson("French Revolution", Era.Modern, true, 250);      // wrong country
        AddLesson("Ottoman Rule", Era.Modern, true, 100);           // no search match

        var catalog = await _catalog.BuildAsync("u1", Era.Modern, 100, "  bulgarian ");

        Assert.Equal([target.Id], catalog.Lessons.Select(l => l.Lesson.Id));
        Assert.Equal([100, 250], catalog.Countries.Select(c => c.Id).Order());
    }

    [Fact]
    public async Task Status_labels_follow_the_players_progress()
    {
        var notStarted = AddLesson("N", Era.Ancient);
        var inProgress = AddLesson("I", Era.Ancient);
        var passed = AddLesson("P", Era.Ancient);
        var failed = AddLesson("F", Era.Ancient);
        _db.UserLessonProgress.AddRange(
            new UserLessonProgress { UserId = "u1", LessonId = inProgress.Id, LastCardIndex = 2 },
            new UserLessonProgress { UserId = "u1", LessonId = passed.Id, BestGrade = UserLessonProgress.PassMark },
            new UserLessonProgress { UserId = "u1", LessonId = failed.Id, BestGrade = UserLessonProgress.PassMark - 1 });
        await _db.SaveChangesAsync();

        var labels = (await _catalog.BuildAsync("u1", null, null, null)).Lessons.ToDictionary(l => l.Lesson.Id, l => l.StatusLabel);

        Assert.Equal("Not started", labels[notStarted.Id]);
        Assert.Equal("In progress", labels[inProgress.Id]);
        Assert.Equal("Passed · 60%", labels[passed.Id]);
        Assert.Equal("Failed · 59%", labels[failed.Id]);
    }
}

public class LessonPagesTests : IClassFixture<HistadorAppFactory>
{
    private readonly HistadorAppFactory _app;

    public LessonPagesTests(HistadorAppFactory app) => _app = app;

    private HttpClient Client()
    {
        var client = _app.CreateClient(new() { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, "player-1");
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Player");
        return client;
    }

    private async Task<(int Published, int Draft)> SeedAsync()
    {
        using var scope = _app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Lessons.RemoveRange(db.Lessons);
        var published = new Lesson { Slug = "rome", TitleEn = "Rise of Rome", SummaryEn = "s", WorldWeight = 50, EstimatedMinutes = 8, Era = Era.Ancient, IsPublished = true };
        var draft = new Lesson { Slug = "draft", TitleEn = "Secret Draft", SummaryEn = "s", WorldWeight = 5, EstimatedMinutes = 5, Era = Era.Ancient };
        db.Lessons.AddRange(published, draft);
        await db.SaveChangesAsync();
        return (published.Id, draft.Id);
    }

    [Fact]
    public async Task Catalog_random_and_play_pages_work_end_to_end()
    {
        var (published, draft) = await SeedAsync();
        var client = Client();

        var catalog = await client.GetStringAsync("/Lessons");
        Assert.Contains("Rise of Rome", catalog);
        Assert.DoesNotContain("Secret Draft", catalog);

        var random = await client.GetAsync("/Random");
        Assert.Equal(HttpStatusCode.Redirect, random.StatusCode);
        Assert.Equal($"/Lessons/Play/{published}?random=True", random.Headers.Location!.OriginalString);

        var play = await client.GetStringAsync(random.Headers.Location.OriginalString);
        Assert.Contains("Random lesson:", play);
        Assert.Contains("Rise of Rome", play);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/Lessons/Play/{draft}")).StatusCode);
    }
}
