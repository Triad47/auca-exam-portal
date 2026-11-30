using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Search;

public enum SearchTarget
{
    UserAccount = 1,
    StudentRecord,
    Course,
    QuestionBank,
    OfficerSession,
    LecturerResults,
    ExamBuilder,
    Monitor,
    Briefing,
    StudentResults,
}

public sealed record SearchHit(string Group, string Title, string Detail, SearchTarget Target, string Id);

// One search box for every role. Each role only finds what it is already allowed to open, and every hit links
// to the page where that person works with it.
public sealed class SearchService(IAppDbContext db, ICurrentUser currentUser, IUserDirectory users, TimeProvider clock)
{
    public const int MinimumLength = 2;
    private const int PerGroup = 8;

    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string? query, CancellationToken cancellationToken)
    {
        var term = query?.Trim() ?? string.Empty;
        if (term.Length < MinimumLength || currentUser.UserId is not { } userId) { return []; }
        if (term.Length > 100) { term = term[..100]; }
        var lower = term.ToLower();
        var hits = new List<SearchHit>();
        var admin = currentUser.IsInRole(Roles.Administrator);
        var officer = currentUser.IsInRole(Roles.ExamOfficer);
        var lecturer = currentUser.IsInRole(Roles.Lecturer);
        var invigilator = currentUser.IsInRole(Roles.Invigilator);
        var student = currentUser.IsInRole(Roles.Student);

        if (admin || officer)
        {
            var people = await users.ListAsync(1, admin ? null : Roles.Student, term, cancellationToken);
            hits.AddRange(people.Items.Take(PerGroup).Select(p => new SearchHit("People", p.FullName,
                string.Join(", ", new[] { RoleLabel(p.Role), p.StudentNumber, p.Email }.Where(x => !string.IsNullOrEmpty(x))),
                p.Role == Roles.Student && officer ? SearchTarget.StudentRecord : SearchTarget.UserAccount, p.Id)));
        }

        var courses = db.Courses.AsNoTracking().Where(c => c.Code.ToLower().Contains(lower) || c.Title.ToLower().Contains(lower));
        if (admin)
        {
            hits.AddRange((await courses.OrderBy(c => c.Code).Take(PerGroup).Select(c => new { c.Id, c.Code, c.Title }).ToListAsync(cancellationToken))
                .Select(c => new SearchHit("Courses", $"{c.Code} {c.Title}", "Course", SearchTarget.Course, c.Id.ToString())));
        }
        else if (lecturer)
        {
            hits.AddRange((await courses.Where(c => c.Lecturers.Any(l => l.LecturerId == userId)).OrderBy(c => c.Code).Take(PerGroup)
                    .Select(c => new { c.Id, c.Code, c.Title }).ToListAsync(cancellationToken))
                .Select(c => new SearchHit("Courses", $"{c.Code} {c.Title}", "Question bank", SearchTarget.QuestionBank, c.Id.ToString())));
        }

        var now = clock.GetUtcNow();
        var sessions = db.ExamSessions.AsNoTracking().Where(s =>
            s.Title.ToLower().Contains(lower) || s.Course!.Code.ToLower().Contains(lower) || s.Course.Title.ToLower().Contains(lower));
        SearchTarget? target = null;
        if (officer) { target = SearchTarget.OfficerSession; }
        else if (lecturer) { sessions = sessions.Where(s => s.Course!.Lecturers.Any(l => l.LecturerId == userId)); }
        else if (invigilator) { sessions = sessions.Where(s => s.Invigilators.Any(i => i.InvigilatorId == userId)); target = SearchTarget.Monitor; }
        else if (student) { sessions = sessions.Where(s => s.Course!.Enrollments.Any(e => e.StudentId == userId)); }
        else { sessions = sessions.Where(_ => false); }

        var found = await sessions.OrderByDescending(s => s.StartsAt).Take(PerGroup)
            .Select(s => new { s.Id, Code = s.Course!.Code, s.Title, s.StartsAt, s.DurationMinutes, Room = s.Room!.Name }).ToListAsync(cancellationToken);
        hits.AddRange(found.Select(s =>
        {
            var ended = s.StartsAt.AddMinutes(s.DurationMinutes) < now;
            var where = target ?? (lecturer ? (ended ? SearchTarget.LecturerResults : SearchTarget.ExamBuilder)
                : ended ? SearchTarget.StudentResults : SearchTarget.Briefing);
            return new SearchHit("Exams", $"{s.Code} {s.Title}", $"{KigaliTime.FormatDay(s.StartsAt)}, {KigaliTime.FormatTime(s.StartsAt)}, {s.Room}", where, s.Id.ToString());
        }));

        return hits;
    }

    private static string RoleLabel(string role) => role switch
    {
        Roles.ExamOfficer => "Exam officer",
        _ => role,
    };
}
