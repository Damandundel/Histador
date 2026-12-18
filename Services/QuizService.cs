using Histador.Data;
using Histador.Models;
using Histador.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Histador.Services
{
    public class QuizService(ApplicationDbContext db, ProgressService mapProgress)
    {
        public const int YearTolerance = 2;

        /// <summary>% answered correctly, rounded down so 59.9% never passes.</summary>
        public static int Grade(int correct, int total) => total == 0 ? 0 : 100 * correct / total;

        public static bool IsCorrect(Question question, int? optionId, int? year) => question.Type == QuestionType.Year
            ? year is not null && question.CorrectYear is not null && Math.Abs((long)year - question.CorrectYear.Value) <= YearTolerance
            : question.Options.Any(o => o.Id == optionId && o.IsCorrect);

        /// <summary>The question the player is on, starting a quiz if allowed. Null when the lesson has to be completed (again) first.</summary>
        public async Task<QuizQuestionViewModel?> GetCurrentAsync(string userId, int lessonId)
        {
            var lesson = await db.Lessons.AsNoTracking().FirstOrDefaultAsync(l => l.Id == lessonId && l.IsPublished);
            if (lesson is null)
                return null;

            var quiz = await db.ActiveQuizzes.FindAsync(userId, lessonId);
            var question = quiz is null ? null : await LoadQuestionAsync(quiz.CurrentQuestionId);
            if (question is null)
            {
                // No quiz running, or an admin deleted the question the player was on: start from scratch.
                quiz = await StartAsync(userId, lessonId, quiz);
                if (quiz is null)
                    return null;
                question = (await LoadQuestionAsync(quiz.CurrentQuestionId))!;
            }

            var options = question.Options.ToArray();
            Random.Shared.Shuffle(options);
            return new QuizQuestionViewModel(lesson.Id, lesson.Title, question, options, quiz!.Answered + 1, quiz.QuestionIds.Count);
        }

        /// <summary>Checks one answer. Null if it isn't for the current question (a refresh, the back button, a double click).</summary>
        public async Task<QuizFeedbackViewModel?> AnswerAsync(string userId, int lessonId, int questionId, int? optionId, int? year)
        {
            var lesson = await db.Lessons.Include(l => l.Cards.OrderBy(c => c.Order)).FirstOrDefaultAsync(l => l.Id == lessonId && l.IsPublished);
            var quiz = await db.ActiveQuizzes.FindAsync(userId, lessonId);
            if (lesson is null || quiz is null || quiz.CurrentQuestionId != questionId)
                return null;
            var question = await LoadQuestionAsync(questionId);
            if (question is null || (question.Type == QuestionType.Year ? year is null : question.Options.All(o => o.Id != optionId)))
                return null;

            var correct = IsCorrect(question, optionId, year);
            quiz.Answered++;
            if (!correct)
                quiz.Mistakes++;
            var number = quiz.Answered;
            var attempt = number == quiz.QuestionIds.Count ? await FinishAsync(quiz) : null;
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return null; // the same answer arrived twice at once; the other request counted it
            }
            if (attempt is not null)
                mapProgress.Forget(userId);

            var answer = question.Type == QuestionType.Year
                ? question.CorrectYear.ToString()!
                : question.Options.First(o => o.IsCorrect).Text;
            var reason = lesson.Cards.SelectMany(c => c.Body.Split('\n'))
                .FirstOrDefault(line => line.Contains(answer, StringComparison.CurrentCultureIgnoreCase));
            return new QuizFeedbackViewModel(lesson.Id, lesson.Title, question, correct, answer, reason, number, quiz.QuestionIds.Count, attempt?.Id);
        }

        public async Task<QuizResultViewModel?> GetResultAsync(string userId, int attemptId)
        {
            var attempt = await db.QuizAttempts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == attemptId && a.UserId == userId);
            if (attempt is null)
                return null;
            var earlier = await db.QuizAttempts.Where(a => a.UserId == userId && a.LessonId == attempt.LessonId && a.Id < attemptId)
                .Select(a => a.Grade).ToListAsync();
            var title = (await db.Lessons.AsNoTracking().FirstAsync(l => l.Id == attempt.LessonId)).Title;
            var earnedHint = attempt.Grade == 100 && !earlier.Contains(100);
            int? previousBest = earlier.Count == 0 ? null : earlier.Max();
            var gain = await mapProgress.GetGainFromQuiz(userId, attempt.LessonId, previousBest, attempt.Grade);
            return new QuizResultViewModel(attempt, title, earnedHint, previousBest, gain);
        }

        private Task<Question?> LoadQuestionAsync(int id) =>
            db.Questions.AsNoTracking().Include(q => q.Options).FirstOrDefaultAsync(q => q.Id == id);

        private async Task<ActiveQuiz?> StartAsync(string userId, int lessonId, ActiveQuiz? broken)
        {
            var progress = await db.UserLessonProgress.FindAsync(userId, lessonId);
            var ids = await db.Questions.Where(q => q.LessonId == lessonId && q.UseInQuiz).Select(q => q.Id).ToArrayAsync();
            if (progress is not { LessonCompletedSinceLastQuiz: true } || ids.Length == 0)
                return null;

            Random.Shared.Shuffle(ids);
            var quiz = broken ?? db.ActiveQuizzes.Add(new ActiveQuiz { UserId = userId, LessonId = lessonId }).Entity;
            quiz.QuestionIds = [.. ids];
            quiz.Answered = quiz.Mistakes = 0;
            await db.SaveChangesAsync();
            return quiz;
        }

        private async Task<QuizAttempt> FinishAsync(ActiveQuiz quiz)
        {
            var total = quiz.QuestionIds.Count;
            var attempt = new QuizAttempt
            {
                UserId = quiz.UserId, LessonId = quiz.LessonId, Mistakes = quiz.Mistakes, Grade = Grade(total - quiz.Mistakes, total),
            };
            db.QuizAttempts.Add(attempt);
            db.ActiveQuizzes.Remove(quiz);

            var progress = (await db.UserLessonProgress.FindAsync(quiz.UserId, quiz.LessonId))!;
            progress.BestGrade = Math.Max(progress.BestGrade ?? 0, attempt.Grade);
            progress.LessonCompletedSinceLastQuiz = false; // retake rule: redo the lesson first
            progress.LastCardIndex = 0;
            if (quiz.Mistakes == 0 && !progress.PerfectAwarded)
            {
                progress.PerfectAwarded = true;
                (await db.Users.FindAsync(quiz.UserId))!.HintPoints++;
            }
            return attempt;
        }
    }
}
