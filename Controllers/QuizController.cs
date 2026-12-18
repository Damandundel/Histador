using Histador.Models;
using Histador.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Histador.Controllers
{
    /// <summary>/Quiz/{lessonId}. Correct answers only leave the server after the player has answered.</summary>
    [Route("Quiz")]
    public class QuizController(QuizService quizzes, UserManager<ApplicationUser> users) : Controller
    {
        private string UserId => users.GetUserId(User)!;

        [HttpGet("{lessonId:int}")]
        public async Task<IActionResult> Question(int lessonId)
        {
            var question = await quizzes.GetCurrentAsync(UserId, lessonId);
            return question is null ? RedirectToAction("Play", "Lessons", new { id = lessonId }) : View(question);
        }

        [HttpPost("{lessonId:int}"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Answer(int lessonId, int questionId, int? optionId, int? year)
        {
            var feedback = await quizzes.AnswerAsync(UserId, lessonId, questionId, optionId, year);
            return feedback is null ? RedirectToAction(nameof(Question), new { lessonId }) : View("Feedback", feedback);
        }

        [HttpGet("Result/{attemptId:int}")]
        public async Task<IActionResult> Result(int attemptId)
        {
            var result = await quizzes.GetResultAsync(UserId, attemptId);
            return result is null ? NotFound() : View(result);
        }
    }
}
