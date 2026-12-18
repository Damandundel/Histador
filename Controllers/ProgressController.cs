using Histador.Models;
using Histador.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Histador.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProgressController(ProgressService progress, UserManager<ApplicationUser> users) : ControllerBase
    {
        /// <summary>The player's explored % per country, keyed by ISO numeric code. Countries without lessons are left out.</summary>
        [HttpGet("countries")]
        public async Task<Dictionary<string, double>> GetCountryProgress() =>
            (await progress.GetCountryPercents(users.GetUserId(User)!)).ToDictionary(c => c.Key, c => Math.Round(c.Value, 1));
    }
}
