using Histador.Data;
using Histador.Models;
using Histador.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Histador.Tests.Lessons;

public class ProgressServiceTests : IDisposable
{
    private const int Bulgaria = 100, France = 250;

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ApplicationDbContext _db;
    private readonly ProgressService _progress;

    public ProgressServiceTests()
    {
        _connection.Open();
        _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _db.Users.Add(new ApplicationUser { Id = "u1", UserName = "u1", DisplayName = "Player1" });
        _db.SaveChanges();
        _progress = new ProgressService(_db, new MemoryCache(new MemoryCacheOptions()));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private Lesson Add(int weight, int? grade, bool published = true, params int[] countries)
    {
        var lesson = new Lesson
        {
            Slug = Guid.NewGuid().ToString(), TitleEn = "t", SummaryEn = "s", WorldWeight = weight, EstimatedMinutes = 5, IsPublished = published,
            Countries = _db.Countries.Where(c => countries.Contains(c.Id)).ToList(),
        };
        _db.Lessons.Add(lesson);
        _db.SaveChanges();
        if (grade is not null)
            _db.UserLessonProgress.Add(new UserLessonProgress { UserId = "u1", LessonId = lesson.Id, BestGrade = grade });
        _db.SaveChanges();
        _progress.Forget("u1");
        return lesson;
    }

    [Fact]
    public async Task Nothing_passed_or_published_is_0_percent()
    {
        Assert.Equal(0, await _progress.GetWorldPercent("u1"));
        Add(50, null);
        Assert.Equal(0, await _progress.GetWorldPercent("u1"));
    }

    [Fact]
    public async Task Everything_at_100_is_100_percent_and_drafts_do_not_count()
    {
        Add(100, 100);
        Add(10, 100);
        Add(90, null, published: false);
        Assert.Equal(100, await _progress.GetWorldPercent("u1"), 6);
    }

    [Fact]
    public async Task Failed_lessons_count_as_0_and_passed_ones_by_weight_and_grade()
    {
        Add(30, 59);
        Add(70, 80);
        Assert.Equal(56, await _progress.GetWorldPercent("u1"), 6); // 70 * 0.8 / 100
    }

    [Fact]
    public async Task A_heavy_lesson_moves_the_world_more_than_a_light_one()
    {
        var ww2 = Add(90, null);
        var small = Add(10, null);
        Assert.Equal(90, await _progress.GetGainFromQuiz("u1", ww2.Id, null, 100), 6);
        Assert.Equal(10, await _progress.GetGainFromQuiz("u1", small.Id, null, 100), 6);
    }

    [Fact]
    public async Task Gain_counts_only_improvements_and_passes()
    {
        var lesson = Add(100, 80);
        Assert.Equal(0, await _progress.GetGainFromQuiz("u1", lesson.Id, null, 59), 6);
        Assert.Equal(20, await _progress.GetGainFromQuiz("u1", lesson.Id, 60, 80), 6);
        Assert.Equal(80, await _progress.GetGainFromQuiz("u1", lesson.Id, 40, 80), 6);
        Assert.Equal(0, await _progress.GetGainFromQuiz("u1", lesson.Id, 80, 60), 6);
    }

    [Fact]
    public async Task Countries_only_use_their_own_lessons()
    {
        Add(40, 100, true, Bulgaria, France);
        Add(60, null, true, France);

        var countries = await _progress.GetCountryPercents("u1");

        Assert.Equal(100, countries["100"], 6);
        Assert.Equal(40, countries["250"], 6);
        Assert.False(countries.ContainsKey("276")); // no lessons yet
    }

    [Fact]
    public async Task Publishing_another_lesson_lowers_the_percent()
    {
        Add(50, 100);
        Assert.Equal(100, await _progress.GetWorldPercent("u1"), 6);
        Add(50, null);
        Assert.Equal(50, await _progress.GetWorldPercent("u1"), 6);
    }
}
