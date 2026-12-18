using Histador.Models;
using Histador.Services;
using Histador.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Histador.Controllers
{
    public class LessonsController(LessonCatalogService catalog, LessonProgressService progress, UserManager<ApplicationUser> users) : Controller
    {
        public async Task<IActionResult> Index(Era? era, int? country, string? q) =>
            View(await catalog.BuildAsync(users.GetUserId(User)!, era, country, q));

        /// <param name="preview">Admin preview from the editor: drafts allowed, and no progress may be saved.</param>
        public async Task<IActionResult> Play(int id, bool random = false, bool preview = false)
        {
            preview = preview && User.IsInRole(Identity.Roles.Admin);
            var lesson = await catalog.FindAsync(id, includeDrafts: preview);
            if (lesson is null)
                return NotFound();
            var saved = preview ? null : await progress.FindAsync(users.GetUserId(User)!, id);
            return View(new LessonPlayViewModel(lesson, random, preview, saved));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCard(int id, int cardIndex) =>
            await progress.SaveCardAsync(users.GetUserId(User)!, id, cardIndex) ? NoContent() : BadRequest();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id) =>
            await progress.CompleteAsync(users.GetUserId(User)!, id) ? NoContent() : BadRequest();

        // Placeholder until the quiz (#15).
        public IActionResult Quiz(int id) => View("ComingSoon", "Quiz");
    }

    public class RandomController(LessonCatalogService catalog) : Controller
    {
        public async Task<IActionResult> Index()
        {
            var id = await catalog.PickRandomPublishedIdAsync(Random.Shared);
            return id is null
                ? View("ComingSoon", "Random lesson")
                : RedirectToAction(nameof(LessonsController.Play), "Lessons", new { id, random = true });
        }
    }
}
