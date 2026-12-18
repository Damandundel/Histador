using Histador.Models;
using Microsoft.EntityFrameworkCore;

namespace Histador.Data.Seed
{
    /// <summary>Development only: one published sample lesson so lesson/quiz/map work can start before real content.</summary>
    public static class DevContentSeeder
    {
        public const string SampleSlug = "fall-of-the-berlin-wall";

        public static async Task SeedAsync(ApplicationDbContext db)
        {
            if (await db.Lessons.AnyAsync(l => l.Slug == SampleSlug))
                return;

            int[] countryIds = [276, 643, 840, 100]; // Germany, Russia, United States, Bulgaria
            db.Lessons.Add(new Lesson
            {
                Slug = SampleSlug,
                WorldWeight = 40,
                EstimatedMinutes = 6,
                Era = Era.Contemporary,
                IsPublished = true,
                TitleEn = "The Fall of the Berlin Wall",
                TitleBg = "Падането на Берлинската стена",
                SummaryEn = "How a wall that split a city for 28 years came down in one night, and took the Eastern Bloc with it.",
                SummaryBg = "Как стена, разделяла един град 28 години, пада за една нощ и повлича след себе си Източния блок.",
                Sources = "Sample content for development. Not fact-checked for launch.",
                Countries = await db.Countries.Where(c => countryIds.Contains(c.Id)).ToListAsync(),
                Cards =
                [
                    new() { Order = 0, Type = CardType.Text,
                        BodyEn = "In **August 1961** East Germany sealed the border through Berlin overnight. Barbed wire soon became a concrete wall.",
                        BodyBg = "През **август 1961 г.** Източна Германия затваря границата през Берлин за една нощ. Бодливата тел скоро става бетонна стена." },
                    new() { Order = 1, Type = CardType.FunFact,
                        BodyEn = "The wall was officially called the \"Anti-Fascist Protection Rampart\" by the East German government.",
                        BodyBg = "Източногерманското правителство официално нарича стената „Антифашистки защитен вал“." },
                    new() { Order = 2, Type = CardType.Text,
                        BodyEn = "On **9 November 1989** a confused press announcement suggested the border was open. Crowds gathered and guards let them through.",
                        BodyBg = "На **9 ноември 1989 г.** объркано съобщение за пресата намеква, че границата е отворена. Тълпи се събират и граничарите ги пропускат." },
                    new() { Order = 3, Type = CardType.Text,
                        BodyEn = "The next day, Bulgaria's leader Todor Zhivkov was removed from power. Within a year Germany was reunified.",
                        BodyBg = "На следващия ден българският лидер Тодор Живков е отстранен от власт. До година Германия е обединена." },
                ],
                Questions =
                [
                    Choice("Which country built the Berlin Wall?", "Коя държава построява Берлинската стена?",
                        ("East Germany", "Източна Германия", true), ("West Germany", "Западна Германия", false),
                        ("Poland", "Полша", false), ("Austria", "Австрия", false)),
                    new() { Type = QuestionType.Year, CorrectYear = 1989,
                        TextEn = "In which year did the Berlin Wall fall?", TextBg = "През коя година пада Берлинската стена?" },
                    Choice("What triggered the crowds on 9 November 1989?", "Какво събира тълпите на 9 ноември 1989 г.?",
                        ("A confused press announcement", "Объркано съобщение за пресата", true), ("A military coup", "Военен преврат", false),
                        ("An earthquake", "Земетресение", false), ("A football match", "Футболен мач", false)),
                    Choice("Which Bulgarian leader lost power the day after?", "Кой български лидер губи властта на следващия ден?",
                        ("Todor Zhivkov", "Тодор Живков", true), ("Georgi Dimitrov", "Георги Димитров", false),
                        ("Zhelyu Zhelev", "Желю Желев", false), ("Vasil Levski", "Васил Левски", false)),
                    new() { Type = QuestionType.Year, CorrectYear = 1961,
                        TextEn = "In which year was the Berlin Wall built?", TextBg = "През коя година е построена Берлинската стена?" },
                ],
            });
            await db.SaveChangesAsync();
        }

        private static Question Choice(string en, string bg, params (string En, string Bg, bool Correct)[] options) => new()
        {
            Type = QuestionType.MultipleChoice,
            TextEn = en,
            TextBg = bg,
            Options = options.Select(o => new AnswerOption { TextEn = o.En, TextBg = o.Bg, IsCorrect = o.Correct }).ToList(),
        };
    }
}
