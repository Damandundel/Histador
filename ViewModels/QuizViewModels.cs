using Histador.Models;

namespace Histador.ViewModels
{
    public record QuizQuestionViewModel(int LessonId, string LessonTitle, Question Question, IReadOnlyList<AnswerOption> Options, int Number, int Total);

    /// <param name="Reason">The line of the lesson that contains the answer, if there is one.</param>
    /// <param name="AttemptId">Set after the last question.</param>
    public record QuizFeedbackViewModel(
        int LessonId, string LessonTitle, Question Question, bool Correct, string Answer, string? Reason, int Number, int Total, int? AttemptId);

    public record QuizResultViewModel(QuizAttempt Attempt, string LessonTitle, bool EarnedHintPoint, int? PreviousBest, double WorldPercentGained)
    {
        public bool Passed => Attempt.Grade >= UserLessonProgress.PassMark;
    }
}
