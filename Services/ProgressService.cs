using Histador.Data;
using Histador.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Histador.Services
{
    /// <summary>
    /// Map progress: sum(weight x best grade) over passed lessons / sum(weight) over all published lessons.
    /// A country's % is the same, using only the lessons that include it.
    /// </summary>
    public class ProgressService(ApplicationDbContext db, IMemoryCache cache)
    {
        private record LessonShare(int LessonId, int Weight, int? BestGrade, List<string> Countries);

        public async Task<double> GetWorldPercent(string userId) => Percent(await LoadAsync(userId));

        /// <summary>Keyed by IsoNumeric. Countries without published lessons are left out.</summary>
        public async Task<Dictionary<string, double>> GetCountryPercents(string userId) =>
            (await LoadAsync(userId))
                .SelectMany(l => l.Countries, (lesson, iso) => (lesson, iso))
                .GroupBy(x => x.iso, x => x.lesson)
                .ToDictionary(g => g.Key, g => Percent(g));

        /// <summary>World % points won by a quiz. 0 when the grade isn't an improvement or isn't a pass.</summary>
        public async Task<double> GetGainFromQuiz(string userId, int lessonId, int? oldGrade, int newGrade)
        {
            var lessons = await LoadAsync(userId);
            double With(int? grade) => Percent(lessons.Select(l => l.LessonId == lessonId ? l with { BestGrade = grade } : l));
            return With(Math.Max(oldGrade ?? 0, newGrade)) - With(oldGrade);
        }

        /// <summary>Call after a quiz changes the player's best grade.</summary>
        public void Forget(string userId) => cache.Remove(Key(userId));

        private static string Key(string userId) => $"progress:{userId}";

        private static double Percent(IEnumerable<LessonShare> lessons)
        {
            double earned = 0, total = 0;
            foreach (var lesson in lessons)
            {
                total += lesson.Weight;
                if (lesson.BestGrade >= UserLessonProgress.PassMark)
                    earned += lesson.Weight * lesson.BestGrade.Value / 100d;
            }
            return total == 0 ? 0 : earned / total * 100;
        }

        private async Task<List<LessonShare>> LoadAsync(string userId) =>
            (await cache.GetOrCreateAsync(Key(userId), entry =>
            {
                // shortcut: newly published lessons take up to a minute to show in the %, and the cache is per server; share it if the app runs on several.
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
                return db.Lessons.Where(l => l.IsPublished)
                    .Select(l => new LessonShare(
                        l.Id,
                        l.WorldWeight,
                        db.UserLessonProgress.Where(p => p.UserId == userId && p.LessonId == l.Id).Select(p => p.BestGrade).FirstOrDefault(),
                        l.Countries.Select(c => c.IsoNumeric).ToList()))
                    .ToListAsync();
            }))!;
    }
}
