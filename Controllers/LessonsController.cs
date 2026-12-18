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
        public async Task<IActionResult> Play(int id, bool random = false)
        {
            var lesson = await catalog.FindPublishedAsync(id);
            return lesson is null ? NotFound() : View(new LessonPlayViewModel(lesson, random));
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
