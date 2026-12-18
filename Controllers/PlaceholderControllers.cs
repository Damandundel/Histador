using Microsoft.AspNetCore.Mvc;

namespace Histador.Controllers
{
    // Placeholder pages for the main sections in the top nav.
    // Each feature issue replaces its controller with the real one (and deletes it from this file).

    public class DuelsController : Controller
    {
        public IActionResult Index() => View("ComingSoon", "Duels");
    }
}
