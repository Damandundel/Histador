using Histador.Models;
using Histador.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Histador.Controllers
{
    [Route("[controller]")]
    public class MapController(ProgressService progress, UserManager<ApplicationUser> users) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index() => View(await progress.GetWorldPercent(users.GetUserId(User)!));
    }
}
