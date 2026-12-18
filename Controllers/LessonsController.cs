using Histador.Models;
using Histador.Services;
using Histador.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Histador.Controllers
{
    public class LessonsController(LessonCatalogService catalog, UserManager<ApplicationUser> users) : Controller
    {
        public async Task<IActionResult> Index(Era? era, int? country, string? q) =>
            View(await catalog.BuildAsync(users.GetUserId(User)!, era, country, q));

        // shortcut: shows the lesson intro only; the lesson player (#14) replaces this view's body.
        /// <param name="preview">Admin preview from the editor: drafts allowed, and no progress may be saved (#14 must honour this).</param>
        public async Task<IActionResult> Play(int id, bool random = false, bool preview = false)
        {
            preview = preview && User.IsInRole(Identity.Roles.Admin);
            var lesson = await catalog.FindAsync(id, includeDrafts: preview);
            return lesson is null ? NotFound() : View(new LessonPlayViewModel(lesson, random, preview));
        }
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
