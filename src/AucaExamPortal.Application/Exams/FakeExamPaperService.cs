using AucaExamPortal.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Exams;

// A fake implementation of Person 2's paper service that provides realistic exam questions
// until the Questions and Exams feature is built.
public sealed class FakeExamPaperService(IAppDbContext db) : IExamPaperService
{
    public async Task<ExamPaperDto?> GetPaperForSessionAsync(int examSessionId, CancellationToken cancellationToken)
    {
        var session = await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.Id == examSessionId)
            .Select(s => new { s.Id, s.Title, CourseCode = s.Course!.Code })
            .SingleOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            return null;
        }

        var questions = new List<PaperQuestionDto>
        {
            new(
                1,
                1,
                "In relational database design, which normal form requires the removal of partial functional dependencies on a composite primary key?",
                QuestionType.MultipleChoice,
                5,
                new List<QuestionChoiceDto>
                {
                    new("A", "First Normal Form (1NF)"),
                    new("B", "Second Normal Form (2NF)"),
                    new("C", "Third Normal Form (3NF)"),
                    new("D", "Boyce-Codd Normal Form (BCNF)"),
                }),
            new(
                2,
                2,
                "State the meaning of atomicity in ACID transaction properties and describe what occurs when one step within a transaction fails.",
                QuestionType.ShortAnswer,
                5,
                []),
            new(
                3,
                3,
                "Write an SQL statement that selects the student number and full name of every student enrolled in the course with code 'SENG 2111', ordered alphabetically by full name.",
                QuestionType.Code,
                10,
                []),
            new(
                4,
                4,
                "Compare pessimistic concurrency control with optimistic concurrency control. Explain the conditions under which an online examination system should prefer optimistic locking over pessimistic locking.",
                QuestionType.Essay,
                10,
                []),
        };

        return new ExamPaperDto(
            session.Id,
            $"{session.CourseCode} {session.Title}",
            "Answer all four questions. Ensure each answer is saved before submitting your paper.",
            30,
            questions);
    }
}
