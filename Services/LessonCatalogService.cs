using Histador.Data;
using Histador.Models;
using Histador.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Histador.Services
{
    public class LessonCatalogService(ApplicationDbContext db)
    {
        public async Task<LessonCatalogViewModel> BuildAsync(string userId, Era? era, int? countryId, string? search)
        {
            // shortcut: filtering runs in memory; fine for the launch catalog (~30 lessons), move it to SQL past a few hundred.
            var lessons = await db.Lessons.AsNoTracking()
                .Where(l => l.IsPublished)
                .Include(l => l.Countries)
                .OrderBy(l => l.Era).ThenBy(l => l.TitleEn)
                .ToListAsync();
            var progress = await db.UserLessonProgress.AsNoTracking()
                .Where(p => p.UserId == userId)
                .ToDictionaryAsync(p => p.LessonId);
            var term = search?.Trim();

            var items = lessons
                .Where(l => era is null || l.Era == era)
                .Where(l => countryId is null || l.Countries.Any(c => c.Id == countryId))
                .Where(l => string.IsNullOrEmpty(term) || new[] { l.TitleEn, l.TitleBg, l.SummaryEn, l.SummaryBg }
                    .Any(text => text?.Contains(term, StringComparison.CurrentCultureIgnoreCase) == true))
                .Select(l => new LessonListItem(l, progress.GetValueOrDefault(l.Id)))
                .ToList();

            var countries = lessons.SelectMany(l => l.Countries).DistinctBy(c => c.Id).OrderBy(c => c.Name).ToList();
            return new LessonCatalogViewModel(items, countries, era, countryId, term);
        }

        /// <summary>Uniformly random published lesson id, including ones the player already did; null if none are published.</summary>
        public async Task<int?> PickRandomPublishedIdAsync(Random random)
        {
            var ids = await db.Lessons.Where(l => l.IsPublished).Select(l => l.Id).ToListAsync();
            return ids.Count == 0 ? null : ids[random.Next(ids.Count)];
        }

        public Task<Lesson?> FindAsync(int id, bool includeDrafts) =>
            db.Lessons.AsNoTracking().Include(l => l.Countries).Include(l => l.Cards.OrderBy(c => c.Order)).FirstOrDefaultAsync(l => l.Id == id && (l.IsPublished || includeDrafts));
    }
}
