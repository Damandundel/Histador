using Histador.Data;
using Histador.Models;
using Microsoft.EntityFrameworkCore;

namespace Histador.Services
{
    public class LessonProgressService(ApplicationDbContext db)
    {
        public Task<UserLessonProgress?> FindAsync(string userId, int lessonId) =>
            db.UserLessonProgress.FirstOrDefaultAsync(p => p.UserId == userId && p.LessonId == lessonId);

        /// <summary>Remembers the card the player is on. False if the lesson isn't published or has no such card.</summary>
        public async Task<bool> SaveCardAsync(string userId, int lessonId, int cardIndex)
        {
            if (cardIndex < 0 || cardIndex >= await CountCardsAsync(lessonId))
                return false;
            (await FindOrAddAsync(userId, lessonId)).LastCardIndex = cardIndex;
            await db.SaveChangesAsync();
            return true;
        }

        /// <summary>Unlocks the quiz. False unless the player has reached the last card.</summary>
        public async Task<bool> CompleteAsync(string userId, int lessonId)
        {
            var cards = await CountCardsAsync(lessonId);
            if (cards == 0)
                return false;
            var progress = await FindOrAddAsync(userId, lessonId);
            if (progress.LastCardIndex < cards - 1)
                return false;
            progress.CompletedAt = DateTime.UtcNow;
            progress.LessonCompletedSinceLastQuiz = true;
            await db.SaveChangesAsync();
            return true;
        }

        private Task<int> CountCardsAsync(int lessonId) =>
            db.Lessons.Where(l => l.Id == lessonId && l.IsPublished).SelectMany(l => l.Cards).CountAsync();

        private async Task<UserLessonProgress> FindOrAddAsync(string userId, int lessonId)
        {
            var progress = await FindAsync(userId, lessonId);
            if (progress is null)
                db.UserLessonProgress.Add(progress = new UserLessonProgress { UserId = userId, LessonId = lessonId });
            return progress;
        }
    }
}
