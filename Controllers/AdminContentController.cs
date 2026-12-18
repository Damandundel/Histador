using System.Text.RegularExpressions;
using Histador.Data;
using Histador.Identity;
using Histador.Models;
using Histador.Services;
using Histador.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Histador.Controllers
{
    /// <summary>Lesson, card and question editor under /Admin. Admins only.</summary>
    [Authorize(Roles = Roles.Admin)]
    [Route("Admin")]
    public class AdminContentController(ApplicationDbContext db) : Controller
    {
        // ---------- Lessons ----------

        [HttpGet("Lessons")]
        public async Task<IActionResult> Lessons(string? q, string? status)
        {
            var lessons = await db.Lessons.AsNoTracking().OrderByDescending(l => l.CreatedAt).ToListAsync();
            var term = q?.Trim();
            // shortcut: filtered in memory; fine for a few hundred lessons.
            lessons = lessons
                .Where(l => status switch { "published" => l.IsPublished, "draft" => !l.IsPublished, _ => true })
                .Where(l => string.IsNullOrEmpty(term) || new[] { l.TitleEn, l.TitleBg, l.Slug }
                    .Any(t => t?.Contains(term, StringComparison.CurrentCultureIgnoreCase) == true))
                .ToList();
            return View(new AdminLessonListPage(lessons, term, status));
        }

        [HttpGet("Lessons/New")]
        public async Task<IActionResult> NewLesson() => View("EditLesson", await EditPageAsync(new LessonForm(), null));

        [HttpGet("Lessons/{id:int}")]
        public async Task<IActionResult> EditLesson(int id)
        {
            var lesson = await LoadLessonAsync(id);
            if (lesson is null) return NotFound();
            var form = new LessonForm
            {
                Id = lesson.Id, TitleEn = lesson.TitleEn, TitleBg = lesson.TitleBg, SummaryEn = lesson.SummaryEn, SummaryBg = lesson.SummaryBg,
                Slug = lesson.Slug, WorldWeight = lesson.WorldWeight, EstimatedMinutes = lesson.EstimatedMinutes, Era = lesson.Era,
                IsPublished = lesson.IsPublished, Sources = lesson.Sources, CountryIds = lesson.Countries.Select(c => c.Id).ToList(),
            };
            return View(await EditPageAsync(form, lesson));
        }

        [HttpPost("Lessons/Save"), ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveLesson([Bind(Prefix = "Form")] LessonForm form)
        {
            var lesson = form.Id == 0 ? new Lesson() : await LoadLessonAsync(form.Id, tracking: true);
            if (lesson is null) return NotFound();

            var slug = string.IsNullOrWhiteSpace(form.Slug) ? Slugify(form.TitleEn) : form.Slug.Trim();
            if (await db.Lessons.AnyAsync(l => l.Slug == slug && l.Id != form.Id))
                ModelState.AddModelError(nameof(form.Slug), $"The slug '{slug}' is already used by another lesson.");
            if (!ModelState.IsValid)
                return View("EditLesson", await EditPageAsync(form, form.Id == 0 ? null : lesson));

            lesson.Slug = slug;
            lesson.TitleEn = form.TitleEn.Trim();
            lesson.TitleBg = form.TitleBg?.Trim();
            lesson.SummaryEn = form.SummaryEn.Trim();
            lesson.SummaryBg = form.SummaryBg?.Trim();
            lesson.WorldWeight = form.WorldWeight;
            lesson.EstimatedMinutes = form.EstimatedMinutes;
            lesson.Era = form.Era;
            lesson.Sources = form.Sources;
            lesson.Countries.Clear();
            lesson.Countries.AddRange(await db.Countries.Where(c => form.CountryIds.Contains(c.Id)).ToListAsync());

            var problems = LessonPublishRules.Problems(lesson);
            lesson.IsPublished = form.IsPublished && problems.Count == 0;
            if (form.Id == 0) db.Lessons.Add(lesson);
            await db.SaveChangesAsync();

            TempData["Message"] = form.IsPublished && !lesson.IsPublished
                ? "Saved as a draft. It can't be published yet; see the checklist below."
                : "Lesson saved.";
            return RedirectToAction(nameof(EditLesson), new { id = lesson.Id });
        }

        [HttpPost("Lessons/{id:int}/Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteLesson(int id)
        {
            var lesson = await db.Lessons.FindAsync(id);
            if (lesson is null) return NotFound();
            db.Lessons.Remove(lesson);
            await db.SaveChangesAsync();
            TempData["Message"] = $"Deleted \"{lesson.TitleEn}\".";
            return RedirectToAction(nameof(Lessons));
        }

        // ---------- Cards ----------

        [HttpGet("Lessons/{lessonId:int}/Cards/New")]
        public async Task<IActionResult> NewCard(int lessonId) =>
            await db.Lessons.AnyAsync(l => l.Id == lessonId) ? View("EditCard", new CardForm { LessonId = lessonId }) : NotFound();

        [HttpGet("Cards/{id:int}")]
        public async Task<IActionResult> EditCard(int id)
        {
            var card = await db.LessonCards.FindAsync(id);
            return card is null ? NotFound() : View(new CardForm
            {
                Id = card.Id, LessonId = card.LessonId, Type = card.Type, ImageUrl = card.ImageUrl, BodyEn = card.BodyEn, BodyBg = card.BodyBg,
            });
        }

        [HttpPost("Cards/Save"), ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCard(CardForm form)
        {
            if (form.Type == CardType.Image && string.IsNullOrWhiteSpace(form.ImageUrl))
                ModelState.AddModelError(nameof(form.ImageUrl), "Image cards need an image URL.");
            if (!ModelState.IsValid) return View("EditCard", form);

            LessonCard? card;
            if (form.Id == 0)
            {
                if (!await db.Lessons.AnyAsync(l => l.Id == form.LessonId)) return NotFound();
                var nextOrder = await db.LessonCards.Where(c => c.LessonId == form.LessonId).Select(c => (int?)c.Order).MaxAsync() + 1 ?? 0;
                card = new LessonCard { LessonId = form.LessonId, Order = nextOrder };
                db.LessonCards.Add(card);
            }
            else if ((card = await db.LessonCards.FindAsync(form.Id)) is null) return NotFound();

            card.Type = form.Type;
            card.ImageUrl = string.IsNullOrWhiteSpace(form.ImageUrl) ? null : form.ImageUrl.Trim();
            card.BodyEn = form.BodyEn;
            card.BodyBg = form.BodyBg;
            await db.SaveChangesAsync();
            return await BackToLessonAsync(card.LessonId, "Card saved.");
        }

        [HttpPost("Cards/{id:int}/Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCard(int id)
        {
            var card = await db.LessonCards.FindAsync(id);
            if (card is null) return NotFound();
            db.LessonCards.Remove(card);
            await db.SaveChangesAsync();
            return await BackToLessonAsync(card.LessonId, "Card deleted.");
        }

        [HttpPost("Cards/{id:int}/Move"), ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveCard(int id, bool up)
        {
            var card = await db.LessonCards.FindAsync(id);
            if (card is null) return NotFound();
            var siblings = db.LessonCards.Where(c => c.LessonId == card.LessonId && c.Id != id);
            var neighbour = up
                ? await siblings.Where(c => c.Order < card.Order).OrderByDescending(c => c.Order).FirstOrDefaultAsync()
                : await siblings.Where(c => c.Order > card.Order).OrderBy(c => c.Order).FirstOrDefaultAsync();
            if (neighbour is not null)
            {
                (card.Order, neighbour.Order) = (neighbour.Order, card.Order);
                await db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(EditLesson), new { id = card.LessonId });
        }

        // ---------- Questions ----------

        [HttpGet("Questions/Pool")]
        public async Task<IActionResult> QuestionPool() =>
            View(await db.Questions.AsNoTracking().Where(q => q.LessonId == null).OrderByDescending(q => q.Id).ToListAsync());

        [HttpGet("Questions/New")]
        public async Task<IActionResult> NewQuestion(int? lessonId)
        {
            var lesson = lessonId is null ? null : await db.Lessons.FindAsync(lessonId);
            if (lessonId is not null && lesson is null) return NotFound();
            return View("EditQuestion", new QuestionEditPage(new QuestionForm { LessonId = lessonId }, lesson));
        }

        [HttpGet("Questions/{id:int}")]
        public async Task<IActionResult> EditQuestion(int id)
        {
            var question = await db.Questions.Include(q => q.Options).FirstOrDefaultAsync(q => q.Id == id);
            if (question is null) return NotFound();
            var form = new QuestionForm
            {
                Id = question.Id, LessonId = question.LessonId, Type = question.Type, TextEn = question.TextEn, TextBg = question.TextBg,
                UseInQuiz = question.UseInQuiz, UseInDuel = question.UseInDuel, CorrectYear = question.CorrectYear,
            };
            var options = question.Options.OrderBy(o => o.Id).ToList();
            for (var i = 0; i < options.Count && i < form.Options.Count; i++)
            {
                form.Options[i] = new OptionForm { TextEn = options[i].TextEn, TextBg = options[i].TextBg };
                if (options[i].IsCorrect) form.CorrectIndex = i;
            }
            var lesson = question.LessonId is null ? null : await db.Lessons.FindAsync(question.LessonId);
            return View(new QuestionEditPage(form, lesson));
        }

        [HttpPost("Questions/Save"), ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveQuestion([Bind(Prefix = "Form")] QuestionForm form)
        {
            var lesson = form.LessonId is null ? null : await db.Lessons.FindAsync(form.LessonId);
            if (form.LessonId is not null && lesson is null) return NotFound();

            if (form.Type == QuestionType.Year && form.CorrectYear is null)
                ModelState.AddModelError(nameof(form.CorrectYear), "Year questions need the correct year.");
            if (form.Type == QuestionType.MultipleChoice)
            {
                if (form.Options.Count != Question.MultipleChoiceOptionCount || form.Options.Any(o => string.IsNullOrWhiteSpace(o.TextEn)))
                    ModelState.AddModelError("", $"Fill in the English text of all {Question.MultipleChoiceOptionCount} options.");
                if (form.CorrectIndex < 0 || form.CorrectIndex >= Question.MultipleChoiceOptionCount)
                    ModelState.AddModelError("", "Mark exactly one option as correct.");
            }
            if (!ModelState.IsValid) return View("EditQuestion", new QuestionEditPage(form, lesson));

            Question? question;
            if (form.Id == 0)
            {
                question = new Question { LessonId = form.LessonId };
                db.Questions.Add(question);
            }
            else if ((question = await db.Questions.Include(q => q.Options).FirstOrDefaultAsync(q => q.Id == form.Id)) is null) return NotFound();

            question.Type = form.Type;
            question.TextEn = form.TextEn.Trim();
            question.TextBg = form.TextBg?.Trim();
            question.UseInQuiz = form.UseInQuiz;
            question.UseInDuel = form.UseInDuel;
            question.CorrectYear = form.Type == QuestionType.Year ? form.CorrectYear : null;
            db.AnswerOptions.RemoveRange(question.Options);
            question.Options = form.Type == QuestionType.MultipleChoice
                ? form.Options.Select((o, i) => new AnswerOption { TextEn = o.TextEn!.Trim(), TextBg = o.TextBg?.Trim(), IsCorrect = i == form.CorrectIndex }).ToList()
                : [];
            await db.SaveChangesAsync();

            return question.LessonId is int lessonId
                ? await BackToLessonAsync(lessonId, "Question saved.")
                : RedirectToAction(nameof(QuestionPool));
        }

        [HttpPost("Questions/{id:int}/Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteQuestion(int id)
        {
            var question = await db.Questions.FindAsync(id);
            if (question is null) return NotFound();
            db.Questions.Remove(question);
            await db.SaveChangesAsync();
            return question.LessonId is int lessonId
                ? await BackToLessonAsync(lessonId, "Question deleted.")
                : RedirectToAction(nameof(QuestionPool));
        }

        // ---------- Helpers ----------

        private Task<Lesson?> LoadLessonAsync(int id, bool tracking = false)
        {
            var query = db.Lessons.Include(l => l.Countries).Include(l => l.Cards).Include(l => l.Questions).ThenInclude(q => q.Options);
            return (tracking ? query : query.AsNoTracking()).FirstOrDefaultAsync(l => l.Id == id);
        }

        private async Task<LessonEditPage> EditPageAsync(LessonForm form, Lesson? lesson)
        {
            var countries = await db.Countries.AsNoTracking().ToListAsync();
            var problems = lesson is null ? [] : LessonPublishRules.Problems(lesson);
            return new LessonEditPage(form, countries.OrderBy(c => c.Name).ToList(), lesson, problems);
        }

        /// <summary>After a card/question change: a published lesson that no longer meets the rules goes back to draft.</summary>
        private async Task<IActionResult> BackToLessonAsync(int lessonId, string message)
        {
            var lesson = await LoadLessonAsync(lessonId, tracking: true);
            if (lesson is { IsPublished: true } && LessonPublishRules.Problems(lesson).Count > 0)
            {
                lesson.IsPublished = false;
                await db.SaveChangesAsync();
                message += " The lesson no longer meets the publishing rules, so it was moved back to draft.";
            }
            TempData["Message"] = message;
            return RedirectToAction(nameof(EditLesson), new { id = lessonId });
        }

        internal static string Slugify(string title)
        {
            var slug = Regex.Replace(title.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            return slug.Length == 0 ? $"lesson-{Guid.NewGuid():N}"[..15] : slug[..Math.Min(slug.Length, 100)];
        }
    }
}
