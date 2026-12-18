using System.Net;
using Histador.Data;
using Histador.Models;
using Histador.Services;
using Histador.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Histador.Tests.Admin;

public class LessonPublishRulesTests
{
    private static Lesson CompleteLesson() => new()
    {
        TitleEn = "T", TitleBg = "Т", SummaryEn = "S", SummaryBg = "С",
        Countries = [new Country { Id = 100 }],
        Cards = Enumerable.Range(0, 3).Select(i => new LessonCard { Order = i, BodyEn = "b", BodyBg = "б" }).ToList(),
        Questions = Enumerable.Range(0, 5).Select(_ => new Question
        {
            TextEn = "q", TextBg = "в",
            Options = Enumerable.Range(0, 4).Select(i => new AnswerOption { TextEn = "o", TextBg = "о", IsCorrect = i == 0 }).ToList(),
        }).ToList(),
    };

    [Fact]
    public void A_complete_lesson_has_no_problems() => Assert.Empty(LessonPublishRules.Problems(CompleteLesson()));

    [Fact]
    public void Each_missing_requirement_is_reported()
    {
        var lesson = CompleteLesson();
        lesson.Cards.RemoveAt(0);
        lesson.Cards[1].BodyBg = null;
        lesson.Questions[0].UseInQuiz = false;
        lesson.Questions[1].Options[2].TextBg = " ";
        lesson.Countries.Clear();
        lesson.SummaryBg = null;

        var problems = LessonPublishRules.Problems(lesson);

        Assert.Contains("Needs at least 3 cards (has 2).", problems);
        Assert.Contains("Needs at least 5 quiz questions (has 4).", problems);
        Assert.Contains("Needs at least 1 country.", problems);
        Assert.Contains("Bulgarian title and summary are missing.", problems);
        Assert.Contains("Bulgarian text is missing on card 2.", problems);
        Assert.Contains("Bulgarian text is missing on 1 question(s).", problems);
    }
}

public class AdminContentFlowTests : IClassFixture<HistadorAppFactory>
{
    private readonly HistadorAppFactory _app;

    public AdminContentFlowTests(HistadorAppFactory app) => _app = app;

    private HttpClient Client(string roles)
    {
        var client = _app.CreateClient(new() { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, "user-" + roles);
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, roles);
        return client;
    }

    private async Task<T> WithDbAsync<T>(Func<ApplicationDbContext, Task<T>> action)
    {
        using var scope = _app.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    [Theory]
    [InlineData("/Admin/Lessons")]
    [InlineData("/Admin/Lessons/New")]
    [InlineData("/Admin/Lessons/1")]
    [InlineData("/Admin/Cards/1")]
    [InlineData("/Admin/Questions/Pool")]
    [InlineData("/Admin/Questions/New")]
    [InlineData("/Admin/Questions/1")]
    public async Task Players_get_403_on_every_admin_route(string url) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await Client("Player").GetAsync(url)).StatusCode);

    [Fact]
    public async Task Players_get_403_on_admin_posts()
    {
        var response = await Client("Player").PostAsync("/Admin/Lessons/1/Delete", new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_builds_a_lesson_from_scratch_and_publishes_it()
    {
        var admin = Client("Player,Admin");

        // 1. Create with "Published" ticked: blocked, saved as draft, reasons shown.
        var created = await admin.SubmitAsync("/Admin/Lessons/New", new Dictionary<string, string>
        {
            ["Form.TitleEn"] = "The Silk Road", ["Form.TitleBg"] = "Пътят на коприната",
            ["Form.SummaryEn"] = "Trade across Asia.", ["Form.SummaryBg"] = "Търговия през Азия.",
            ["Form.WorldWeight"] = "35", ["Form.EstimatedMinutes"] = "7", ["Form.Era"] = "Medieval",
            ["Form.CountryIds"] = "156", ["Form.IsPublished"] = "true",
        }, "/Admin/Lessons/Save");
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var editUrl = created.Headers.Location!.OriginalString;
        var lessonId = int.Parse(editUrl.Split('/').Last());

        var editPage = await admin.GetStringAsync(editUrl);
        Assert.Contains("Saved as a draft", editPage);
        Assert.Contains("Needs at least 3 cards (has 0).", editPage);
        Assert.False(await WithDbAsync(db => db.Lessons.Where(l => l.Id == lessonId).Select(l => l.IsPublished).SingleAsync()));
        Assert.Equal("the-silk-road", await WithDbAsync(db => db.Lessons.Where(l => l.Id == lessonId).Select(l => l.Slug).SingleAsync()));

        // 2. Cards, then move the last one to the top.
        foreach (var body in new[] { "First", "Second", "Third" })
            Assert.Equal(HttpStatusCode.Redirect, (await admin.SubmitAsync($"/Admin/Lessons/{lessonId}/Cards/New", new Dictionary<string, string>
            {
                ["LessonId"] = lessonId.ToString(), ["Type"] = "Text", ["BodyEn"] = body, ["BodyBg"] = body + " BG",
            }, "/Admin/Cards/Save")).StatusCode);
        var thirdId = await WithDbAsync(db => db.LessonCards.Where(c => c.LessonId == lessonId && c.BodyEn == "Third").Select(c => c.Id).SingleAsync());
        await admin.SubmitAsync(editUrl, new Dictionary<string, string>(), $"/Admin/Cards/{thirdId}/Move?up=true");
        await admin.SubmitAsync(editUrl, new Dictionary<string, string>(), $"/Admin/Cards/{thirdId}/Move?up=true");
        Assert.Equal(["Third", "First", "Second"], await WithDbAsync(db =>
            db.LessonCards.Where(c => c.LessonId == lessonId).OrderBy(c => c.Order).Select(c => c.BodyEn).ToListAsync()));

        // 3. Five questions: four multiple choice and one year question that's kept out of duels.
        for (var i = 0; i < 4; i++)
            Assert.Equal(HttpStatusCode.Redirect, (await admin.SubmitAsync($"/Admin/Questions/New?lessonId={lessonId}", new Dictionary<string, string>
            {
                ["Form.LessonId"] = lessonId.ToString(), ["Form.Type"] = "MultipleChoice", ["Form.TextEn"] = $"Q{i}", ["Form.TextBg"] = $"В{i}",
                ["Form.UseInQuiz"] = "true", ["Form.UseInDuel"] = "true", ["Form.CorrectIndex"] = "2",
                ["Form.Options[0].TextEn"] = "a", ["Form.Options[0].TextBg"] = "а", ["Form.Options[1].TextEn"] = "b", ["Form.Options[1].TextBg"] = "б",
                ["Form.Options[2].TextEn"] = "c", ["Form.Options[2].TextBg"] = "в", ["Form.Options[3].TextEn"] = "d", ["Form.Options[3].TextBg"] = "г",
            }, "/Admin/Questions/Save")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await admin.SubmitAsync($"/Admin/Questions/New?lessonId={lessonId}", new Dictionary<string, string>
        {
            ["Form.LessonId"] = lessonId.ToString(), ["Form.Type"] = "Year", ["Form.TextEn"] = "When?", ["Form.TextBg"] = "Кога?",
            ["Form.UseInQuiz"] = "true", ["Form.UseInDuel"] = "false", ["Form.CorrectYear"] = "-130",
        }, "/Admin/Questions/Save")).StatusCode);

        var questions = await WithDbAsync(db => db.Questions.Include(q => q.Options).Where(q => q.LessonId == lessonId).ToListAsync());
        Assert.Equal(5, questions.Count);
        Assert.All(questions.Where(q => q.Type == QuestionType.MultipleChoice), q =>
            Assert.Equal("c", Assert.Single(q.Options, o => o.IsCorrect).TextEn));
        var year = Assert.Single(questions, q => q.Type == QuestionType.Year);
        Assert.Equal(-130, year.CorrectYear);
        Assert.False(year.UseInDuel);
        Assert.Empty(year.Options);

        // 4. Publish: now allowed, and players can see it.
        Assert.Contains("Ready to publish", await admin.GetStringAsync(editUrl));
        await admin.SubmitAsync(editUrl, new Dictionary<string, string>
        {
            ["Form.Id"] = lessonId.ToString(), ["Form.TitleEn"] = "The Silk Road", ["Form.TitleBg"] = "Пътят на коприната",
            ["Form.SummaryEn"] = "Trade across Asia.", ["Form.SummaryBg"] = "Търговия през Азия.", ["Form.Slug"] = "the-silk-road",
            ["Form.WorldWeight"] = "35", ["Form.EstimatedMinutes"] = "7", ["Form.Era"] = "Medieval",
            ["Form.CountryIds"] = "156", ["Form.IsPublished"] = "true",
        }, "/Admin/Lessons/Save");
        Assert.True(await WithDbAsync(db => db.Lessons.Where(l => l.Id == lessonId).Select(l => l.IsPublished).SingleAsync()));
        Assert.Contains("The Silk Road", await Client("Player").GetStringAsync("/Lessons"));

        // 5. Deleting a card breaks the rules, so the lesson goes back to draft.
        await admin.SubmitAsync(editUrl, new Dictionary<string, string>(), $"/Admin/Cards/{thirdId}/Delete");
        Assert.False(await WithDbAsync(db => db.Lessons.Where(l => l.Id == lessonId).Select(l => l.IsPublished).SingleAsync()));
    }

    [Fact]
    public async Task Invalid_questions_are_rejected_with_reasons()
    {
        var response = await Client("Player,Admin").SubmitAsync("/Admin/Questions/New", new Dictionary<string, string>
        {
            ["Form.Type"] = "MultipleChoice", ["Form.TextEn"] = "Pool question", ["Form.CorrectIndex"] = "0",
            ["Form.Options[0].TextEn"] = "only one",
        }, "/Admin/Questions/Save");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Fill in the English text of all 4 options.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Preview_shows_drafts_to_admins_only()
    {
        var draftId = await WithDbAsync(async db =>
        {
            var draft = new Lesson { Slug = "preview-draft", TitleEn = "Preview Draft", SummaryEn = "s", WorldWeight = 5, EstimatedMinutes = 5 };
            db.Lessons.Add(draft);
            await db.SaveChangesAsync();
            return draft.Id;
        });

        var adminView = await Client("Player,Admin").GetAsync($"/Lessons/Play/{draftId}?preview=true");
        Assert.Equal(HttpStatusCode.OK, adminView.StatusCode);
        Assert.Contains("Progress isn't saved", await adminView.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.NotFound, (await Client("Player").GetAsync($"/Lessons/Play/{draftId}?preview=true")).StatusCode);
    }
}
