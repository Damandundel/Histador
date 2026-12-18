using System.Globalization;
using System.Text.Json;
using Histador.Data;
using Histador.Data.Seed;
using Histador.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Histador.Tests.Content;

public class ContentModelTests
{
    [Theory]
    [InlineData("bg-BG", "Здравей", "Здравей")]
    [InlineData("bg-BG", null, "Hello")]
    [InlineData("bg-BG", "  ", "Hello")]
    [InlineData("en-US", "Здравей", "Hello")]
    public void Localized_pick_prefers_bulgarian_only_when_present(string culture, string? bg, string expected)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(culture);
        try { Assert.Equal(expected, Localized.Pick("Hello", bg)); }
        finally { CultureInfo.CurrentUICulture = previous; }
    }

    [Fact]
    public void Every_map_country_with_an_id_is_seeded_with_both_names()
    {
        var atlasIds = AtlasCountryIds();
        var seeded = CountrySeed.All;

        Assert.Equal(atlasIds.Order(), seeded.Select(c => c.IsoNumeric).Order());
        Assert.All(seeded, c =>
        {
            Assert.Equal(int.Parse(c.IsoNumeric), c.Id);
            Assert.Matches("^[A-Z]{2}$", c.IsoAlpha2);
            Assert.NotEqual(c.IsoAlpha2, c.NameEn); // ICU returns the code when it has no name
            Assert.False(string.IsNullOrWhiteSpace(c.NameEn));
            Assert.False(string.IsNullOrWhiteSpace(c.NameBg));
        });
        Assert.Equal("България", seeded.Single(c => c.IsoNumeric == "100").NameBg);
    }

    [Fact]
    public async Task Dev_seed_creates_one_complete_sample_lesson_once()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();

        await DevContentSeeder.SeedAsync(db);
        await DevContentSeeder.SeedAsync(db); // idempotent

        var lesson = await db.Lessons.Include(l => l.Countries).Include(l => l.Cards)
            .Include(l => l.Questions).ThenInclude(q => q.Options).SingleAsync();
        Assert.True(lesson.IsPublished);
        Assert.Equal(4, lesson.Countries.Count);
        Assert.True(lesson.Cards.Count >= 3);
        Assert.Equal(5, lesson.Questions.Count);
        Assert.All(lesson.Questions.Where(q => q.Type == QuestionType.MultipleChoice), q =>
        {
            Assert.Equal(Question.MultipleChoiceOptionCount, q.Options.Count);
            Assert.Single(q.Options, o => o.IsCorrect);
        });
        Assert.All(lesson.Questions.Where(q => q.Type == QuestionType.Year), q => Assert.NotNull(q.CorrectYear));
    }

    private static IEnumerable<string> AtlasCountryIds()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Histador.csproj"))) dir = dir.Parent;
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir.FullName, "wwwroot/lib/world-atlas/countries-50m.json")));
        return json.RootElement.GetProperty("objects").GetProperty("countries").GetProperty("geometries").EnumerateArray()
            .Where(g => g.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String)
            .Select(g => g.GetProperty("id").GetString()!)
            .Distinct().ToList();
    }
}
