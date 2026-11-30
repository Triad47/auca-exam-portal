using System.Globalization;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Domain.Results;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Home;

// Read only. Answers "what needs me now" for the signed in person's role, so every home screen leads with real work.
public sealed class HomeService(IAppDbContext db, ICurrentUser currentUser, IUserDirectory users, TimeProvider clock)
{
    private static readonly TimeSpan NewFor = TimeSpan.FromDays(1);

    public async Task<HomeDto?> GetAsync(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId) { return null; }
        var people = await users.GetByIdsAsync([userId], cancellationToken);
        var firstName = people.TryGetValue(userId, out var person) ? person.FullName.Split(' ')[0] : string.Empty;

        // Accounts hold one role (UserService creates each user with a single role). Administrators also count as every
        // staff role, so they are checked first to get their own home.
        if (currentUser.IsInRole(Roles.Administrator)) { return await ForAdministratorAsync(firstName, cancellationToken); }
        if (currentUser.IsInRole(Roles.Student)) { return await ForStudentAsync(userId, firstName, cancellationToken); }
        if (currentUser.IsInRole(Roles.Lecturer)) { return await ForLecturerAsync(userId, firstName, cancellationToken); }
        if (currentUser.IsInRole(Roles.ExamOfficer)) { return await ForExamOfficerAsync(firstName, cancellationToken); }
        if (currentUser.IsInRole(Roles.Moderator)) { return await ForModeratorAsync(firstName, cancellationToken); }
        if (currentUser.IsInRole(Roles.Invigilator)) { return await ForInvigilatorAsync(userId, firstName, cancellationToken); }
        return null;
    }

    private async Task<HomeDto> ForLecturerAsync(string userId, string firstName, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var courses = await db.Courses.AsNoTracking().Where(c => c.Lecturers.Any(l => l.LecturerId == userId))
            .OrderBy(c => c.Code).Select(c => new { c.Id, c.Code, c.Title }).ToListAsync(cancellationToken);
        var courseIds = courses.Select(c => c.Id).ToList();
        var sessions = await LoadSessionsAsync(courseIds, cancellationToken);

        var pendingPapers = await db.GradingSubmissions.AsNoTracking()
            .Where(s => courseIds.Contains(s.CourseId) && s.RecordedAt == null && s.Grades.Any(g => g.Score == null))
            .Select(s => new { s.ExamSessionId, s.CourseId, s.SubmittedAt }).ToListAsync(cancellationToken);
        var questions = await db.Questions.AsNoTracking().Where(q => courseIds.Contains(q.CourseId))
            .Select(q => new { q.CourseId, q.Status }).ToListAsync(cancellationToken);
        var exams = await db.Exams.AsNoTracking().Where(e => courseIds.Contains(e.CourseId))
            .Select(e => new { e.Id, e.ExamSessionId, e.PublishedAt }).ToListAsync(cancellationToken);

        var tasks = new List<HomeTask>();
        foreach (var group in pendingPapers.GroupBy(p => p.ExamSessionId).OrderBy(g => g.Min(p => p.SubmittedAt)))
        {
            var session = sessions.Single(s => s.Id == group.Key);
            tasks.Add(new HomeTask(group.Count(), "Papers to grade", $"{session.Name}. Objective answers are already marked.",
                $"Held {Day(session.StartsAt)}", HomeTone.Warning, new HomeLink(HomeDestination.GradingQueue)));
        }

        foreach (var course in courses)
        {
            var returned = questions.Count(q => q.CourseId == course.Id && q.Status == QuestionStatus.Returned);
            if (returned > 0)
            {
                tasks.Add(new HomeTask(returned, "Questions returned by the moderator", $"{course.Code}. Read the comments, revise and submit again.",
                    "Changes asked", HomeTone.Danger, new HomeLink(HomeDestination.QuestionBank, course.Id.ToString(CultureInfo.InvariantCulture))));
            }
        }

        var unready = sessions.Where(s => s.StartsAt > now && s.StartsAt < now.AddDays(21))
            .Select(s => new { Session = s, Exam = exams.SingleOrDefault(e => e.ExamSessionId == s.Id) })
            .Where(x => x.Exam?.PublishedAt is null).ToList();
        foreach (var item in unready)
        {
            var link = item.Exam is null ? new HomeLink(HomeDestination.CreateExam) : new HomeLink(HomeDestination.BuildExam, item.Exam.Id.ToString(CultureInfo.InvariantCulture));
            tasks.Add(new HomeTask(1, item.Exam is null ? "Exam to create" : "Exam to finish and publish",
                $"{item.Session.Name}, {Day(item.Session.StartsAt)}. Students cannot sit it until it is published.",
                $"{DaysUntil(item.Session.StartsAt, now)} left", HomeTone.Info, link));
        }

        var waiting = questions.Count(q => q.Status == QuestionStatus.Submitted);

        HomeNextStep next;
        if (pendingPapers.Count > 0)
        {
            var first = sessions.Single(s => s.Id == pendingPapers.OrderBy(p => p.SubmittedAt).First().ExamSessionId);
            next = new HomeNextStep($"{Plural(pendingPapers.Count, "paper is", "papers are")} waiting for essay grading, starting with {first.Name}. Results cannot be published until every paper has a mark.",
                "Grade essays", new HomeLink(HomeDestination.GradingQueue));
        }
        else if (unready.Count > 0)
        {
            var soonest = unready.OrderBy(x => x.Session.StartsAt).First();
            next = new HomeNextStep($"{soonest.Session.Name} on {Day(soonest.Session.StartsAt)} has no published exam yet.",
                soonest.Exam is null ? "Create exam" : "Finish exam",
                soonest.Exam is null ? new HomeLink(HomeDestination.CreateExam) : new HomeLink(HomeDestination.BuildExam, soonest.Exam.Id.ToString(CultureInfo.InvariantCulture)));
        }
        else
        {
            next = new HomeNextStep("Nothing needs you right now. Grading is up to date and every upcoming exam is published.", null, null);
        }

        var table = new HomeTable("My courses",
            [new("Course"), new("Approved questions", true), new("Next exam"), new("Grading")],
            courses.Select(c =>
            {
                var approved = questions.Count(q => q.CourseId == c.Id && q.Status == QuestionStatus.Approved);
                var nextSession = sessions.Where(s => s.CourseId == c.Id && s.EndsAt > now).MinBy(s => s.StartsAt);
                var left = pendingPapers.Count(p => p.CourseId == c.Id);
                return new HomeRow(
                    [$"{c.Code} {c.Title}", $"{approved} of {questions.Count(q => q.CourseId == c.Id)}", nextSession is null ? "None scheduled" : Day(nextSession.StartsAt),
                        left == 0 ? "Up to date" : Plural(left, "paper", "papers") + " left"],
                    new HomeLink(HomeDestination.QuestionBank, c.Id.ToString(CultureInfo.InvariantCulture)),
                    null, HomeTone.Neutral);
            }).ToList(),
            "You are not assigned to any course yet. Ask your administrator to add you as the lecturer of your courses.");

        return new HomeDto(firstName, next, tasks, "No grading, revisions or exams are waiting on you.",
            "Coming up", Upcoming(sessions, now, HomeDestination.ExamBuilder), "No exams are scheduled for your courses.", table,
            waiting > 0 ? $"{Plural(waiting, "question is", "questions are")} with the moderator. Nothing is needed from you until they are approved or returned." : null);
    }

    private async Task<HomeDto> ForExamOfficerAsync(string firstName, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var sessions = await LoadSessionsAsync(null, cancellationToken);
        var appeals = await db.Appeals.AsNoTracking().Where(a => a.Status == AppealStatus.Open)
            .Select(a => new { a.Id, a.SubmittedAt }).ToListAsync(cancellationToken);
        var published = await db.ResultPublications.AsNoTracking().Select(p => new { p.ExamSessionId, p.PublishedAt }).ToListAsync(cancellationToken);
        var marks = await db.ResultEntries.AsNoTracking().Select(r => new { r.ExamSessionId, r.StudentId }).Distinct().ToListAsync(cancellationToken);
        var publishedExams = await db.Exams.AsNoTracking().Where(e => e.PublishedAt != null).Select(e => e.ExamSessionId).ToListAsync(cancellationToken);
        var stillGrading = await db.GradingSubmissions.AsNoTracking().Where(g => g.RecordedAt == null)
            .Select(g => g.ExamSessionId).Distinct().ToListAsync(cancellationToken);

        var ended = sessions.Where(s => s.EndsAt <= now).OrderByDescending(s => s.StartsAt).Take(8)
            .Select(s => new
            {
                Session = s,
                Marks = marks.Count(m => m.ExamSessionId == s.Id),
                PublishedAt = published.SingleOrDefault(p => p.ExamSessionId == s.Id)?.PublishedAt,
            }).ToList();
        // Ready once grading is finished and at least one student has a mark. Students who did not sit the exam do not hold it up.
        var ready = ended.Where(e => e.PublishedAt is null && e.Marks > 0 && !stillGrading.Contains(e.Session.Id)).ToList();
        var live = sessions.Where(s => s.StartsAt <= now && s.EndsAt > now).ToList();
        var soon = sessions.Where(s => s.StartsAt > now && s.StartsAt < now.AddDays(14)).ToList();

        var tasks = new List<HomeTask>();
        var concerned = await db.IntegrityEvents.AsNoTracking()
            .Where(e => e.EventType != Domain.Integrity.IntegrityEventType.InvigilatorWarning)
            .Select(e => new { e.ExamSessionId, e.StudentId })
            .Union(db.IncidentReports.AsNoTracking().Where(i => i.StudentId != null).Select(i => new { i.ExamSessionId, StudentId = i.StudentId! }))
            .Where(x => !db.IntegrityCases.Any(c => c.ExamSessionId == x.ExamSessionId && c.StudentId == x.StudentId))
            .ToListAsync(cancellationToken);
        var endedIds = sessions.Where(s => s.EndsAt <= now).Select(s => s.Id).ToHashSet();
        var waiting = concerned.Where(c => endedIds.Contains(c.ExamSessionId)).ToList();
        if (waiting.Count > 0)
        {
            tasks.Add(new HomeTask(waiting.Count, "Conduct waiting for a decision",
                $"{Plural(waiting.Select(w => w.ExamSessionId).Distinct().Count(), "exam has", "exams have")} flags or incident reports nobody has decided on yet.",
                "Review", HomeTone.Warning, new HomeLink(HomeDestination.ConductReports)));
        }

        if (appeals.Count > 0)
        {
            tasks.Add(new HomeTask(appeals.Count, "Appeals waiting for a decision", "Students are waiting. Corrected marks are added to the results record.",
                $"Oldest {Day(appeals.Min(a => a.SubmittedAt))}", HomeTone.Warning, new HomeLink(HomeDestination.Appeals), appeals.Any(a => now - a.SubmittedAt < NewFor)));
        }

        foreach (var item in ready)
        {
            var detail = item.Marks >= item.Session.Students
                ? $"{item.Session.Name}, {When(item.Session.StartsAt)}. Every student has a mark."
                : $"{item.Session.Name}, {When(item.Session.StartsAt)}. Grading is finished. {item.Marks} of {item.Session.Students} students {(item.Marks == 1 ? "has" : "have")} a mark.";
            tasks.Add(new HomeTask(item.Marks, "Marks ready to publish", detail, "Ready", HomeTone.Success,
                new HomeLink(HomeDestination.SessionResults, item.Session.Id.ToString(CultureInfo.InvariantCulture))));
        }

        foreach (var session in soon.Where(s => s.Invigilators == 0))
        {
            tasks.Add(new HomeTask(1, "Session without an invigilator", $"{session.Name}, {Day(session.StartsAt)} in {session.Room}.", $"{DaysUntil(session.StartsAt, now)} left",
                HomeTone.Danger, new HomeLink(HomeDestination.SessionDetails, session.Id.ToString(CultureInfo.InvariantCulture))));
        }

        foreach (var session in soon.Where(s => s.StartsAt < now.AddDays(7) && !publishedExams.Contains(s.Id)))
        {
            tasks.Add(new HomeTask(1, "Exam paper not published yet", $"{session.Name}, {Day(session.StartsAt)}. The lecturer still has to publish it.", $"{DaysUntil(session.StartsAt, now)} left",
                HomeTone.Info, new HomeLink(HomeDestination.SessionDetails, session.Id.ToString(CultureInfo.InvariantCulture))));
        }

        var next = appeals.Count > 0
            ? new HomeNextStep($"{Plural(appeals.Count, "student appeal is", "student appeals are")} waiting for your decision.", "Decide appeals", new HomeLink(HomeDestination.Appeals))
            : ready.Count > 0
                ? new HomeNextStep($"{ready[0].Session.Name} on {When(ready[0].Session.StartsAt)} is graded and ready to publish.", "Publish results",
                    new HomeLink(HomeDestination.SessionResults, ready[0].Session.Id.ToString(CultureInfo.InvariantCulture)))
                : live.Count > 0
                    ? new HomeNextStep($"{live[0].Name} is running now in {live[0].Room} until {KigaliTime.FormatTime(live[0].EndsAt)}.", "Open session",
                        new HomeLink(HomeDestination.SessionDetails, live[0].Id.ToString(CultureInfo.InvariantCulture)))
                    : new HomeNextStep($"No decisions are waiting. {Plural(soon.Count, "exam is", "exams are")} scheduled in the next two weeks.", "Schedule exam", new HomeLink(HomeDestination.ScheduleExam));

        var table = new HomeTable("Results",
            [new("Exam"), new("Date"), new("Marks in", true)],
            ended.Select(e => new HomeRow([e.Session.Name, When(e.Session.StartsAt), $"{e.Marks} of {e.Session.Students}"],
                new HomeLink(HomeDestination.SessionResults, e.Session.Id.ToString(CultureInfo.InvariantCulture)),
                e.PublishedAt is not null ? $"Published {Day(e.PublishedAt.Value)}"
                    : stillGrading.Contains(e.Session.Id) ? "Waiting for grading"
                    : e.Marks > 0 ? "Ready to publish" : "No marks yet",
                e.PublishedAt is not null ? HomeTone.Neutral
                    : stillGrading.Contains(e.Session.Id) ? HomeTone.Warning
                    : e.Marks > 0 ? HomeTone.Success : HomeTone.Neutral)).ToList(),
            "No exams have taken place yet. Results appear here once a session ends.", new HomeLink(HomeDestination.ExamSessions), "All exam sessions");

        return new HomeDto(firstName, next, tasks, "No appeals, results or scheduling problems are waiting on you.",
            "Coming up", Upcoming(sessions, now, HomeDestination.SessionDetails), "No exams are scheduled. Schedule the first session of the semester.", table);
    }

    private async Task<HomeDto> ForModeratorAsync(string firstName, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var waiting = await db.Questions.AsNoTracking().Where(q => q.Status == QuestionStatus.Submitted).OrderBy(q => q.CreatedAt)
            .Join(db.Courses, q => q.CourseId, c => c.Id, (q, c) => new { q.Id, q.Text, q.Type, q.Marks, q.CourseId, Course = c.Code })
            .ToListAsync(cancellationToken);
        var sessions = await LoadSessionsAsync(null, cancellationToken);

        var tasks = waiting.GroupBy(q => q.Course).OrderBy(g => g.Key).Select(group =>
        {
            var nextExam = sessions.Where(s => s.CourseId == group.First().CourseId && s.StartsAt > now).MinBy(s => s.StartsAt);
            return new HomeTask(group.Count(), $"Questions in {group.Key}",
                nextExam is null ? "No exam is scheduled for this course yet." : $"Lecturers need approved questions before {nextExam.Name} on {Day(nextExam.StartsAt)}.",
                nextExam is null ? null : $"Exam in {DaysUntil(nextExam.StartsAt, now)}", nextExam is not null && nextExam.StartsAt < now.AddDays(14) ? HomeTone.Warning : HomeTone.Neutral,
                new HomeLink(HomeDestination.ReviewQuestion, group.First().Id.ToString(CultureInfo.InvariantCulture)));
        }).ToList();

        var next = waiting.Count > 0
            ? new HomeNextStep($"{Plural(waiting.Count, "question is", "questions are")} waiting for your review. Approved questions become available to the exam builder.",
                "Review next question", new HomeLink(HomeDestination.ReviewQuestion, waiting[0].Id.ToString(CultureInfo.InvariantCulture)))
            : new HomeNextStep("No questions are waiting for review. New ones appear here as soon as lecturers submit them.", null, null);

        var table = new HomeTable("Waiting for review",
            [new("Question"), new("Course"), new("Type"), new("Marks", true)],
            waiting.Take(8).Select(q => new HomeRow([Shorten(q.Text), q.Course, TypeName(q.Type), q.Marks.ToString("0.##", CultureInfo.InvariantCulture)],
                new HomeLink(HomeDestination.ReviewQuestion, q.Id.ToString(CultureInfo.InvariantCulture)))).ToList(),
            "Nothing to review.", waiting.Count > 8 ? new HomeLink(HomeDestination.ModerationQueue) : null, waiting.Count > 8 ? $"All {waiting.Count} questions" : null);

        return new HomeDto(firstName, next, tasks, "Every submitted question has been reviewed.",
            "Coming up", Upcoming(sessions, now, null), "No exams are scheduled.", table);
    }

    private async Task<HomeDto> ForInvigilatorAsync(string userId, string firstName, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var sessionIds = await db.ExamSessions.AsNoTracking().Where(s => s.Invigilators.Any(i => i.InvigilatorId == userId))
            .Select(s => s.Id).ToListAsync(cancellationToken);
        var sessions = (await LoadSessionsAsync(null, cancellationToken)).Where(s => sessionIds.Contains(s.Id)).ToList();
        var live = sessions.Where(s => s.StartsAt <= now && s.EndsAt > now).ToList();
        var liveIds = live.Select(s => s.Id).ToList();
        var flags = await db.IntegrityEvents.AsNoTracking().Where(e => liveIds.Contains(e.ExamSessionId) && !e.Reviewed)
            .Select(e => new { e.ExamSessionId, e.Timestamp }).ToListAsync(cancellationToken);
        var attempts = await db.Attempts.AsNoTracking().Where(a => liveIds.Contains(a.ExamSessionId))
            .Select(a => new { a.ExamSessionId, a.Status }).ToListAsync(cancellationToken);

        var tasks = new List<HomeTask>();
        foreach (var session in live)
        {
            var open = flags.Count(f => f.ExamSessionId == session.Id);
            if (open > 0)
            {
                tasks.Add(new HomeTask(open, "Integrity flags to review", $"{session.Name}. Flags are for your judgement; nothing happens to the student automatically.",
                    "Unreviewed", HomeTone.Warning, new HomeLink(HomeDestination.LiveMonitor, session.Id.ToString(CultureInfo.InvariantCulture)), flags.Any(f => f.ExamSessionId == session.Id && now - f.Timestamp < TimeSpan.FromMinutes(15))));
            }

            var writing = attempts.Count(a => a.ExamSessionId == session.Id && a.Status == AttemptStatus.InProgress);
            var submitted = attempts.Count(a => a.ExamSessionId == session.Id && a.Status == AttemptStatus.Submitted);
            tasks.Add(new HomeTask(writing, "Students writing now", $"{session.Name} in {session.Room}. {submitted} submitted, {Math.Max(0, session.Students - writing - submitted)} not started.",
                $"Ends {KigaliTime.FormatTime(session.EndsAt)}", HomeTone.Info, new HomeLink(HomeDestination.LiveMonitor, session.Id.ToString(CultureInfo.InvariantCulture))));
        }

        var upcoming = sessions.Where(s => s.StartsAt > now).OrderBy(s => s.StartsAt).ToList();
        var next = live.Count > 0
            ? new HomeNextStep(flags.Count > 0
                    ? $"{live[0].Name} is running now in {live[0].Room}. {Plural(flags.Count, "integrity flag is", "integrity flags are")} waiting for your review."
                    : $"{live[0].Name} is running now in {live[0].Room} until {KigaliTime.FormatTime(live[0].EndsAt)}.",
                "Open live monitor", new HomeLink(HomeDestination.LiveMonitor, live[0].Id.ToString(CultureInfo.InvariantCulture)))
            : upcoming.Count > 0
                ? new HomeNextStep($"Your next session is {upcoming[0].Name} on {Day(upcoming[0].StartsAt)} at {KigaliTime.FormatTime(upcoming[0].StartsAt)} in {upcoming[0].Room}.", null, null)
                : new HomeNextStep("You have no sessions assigned. The exam office assigns invigilators when it schedules a session.", null, null);

        var table = new HomeTable("Your sessions",
            [new("Exam"), new("Date"), new("Time"), new("Room")],
            sessions.Where(s => s.EndsAt > now).OrderBy(s => s.StartsAt).Select(s => new HomeRow(
                [s.Name, Day(s.StartsAt), $"{KigaliTime.FormatTime(s.StartsAt)} to {KigaliTime.FormatTime(s.EndsAt)}", s.Room],
                new HomeLink(HomeDestination.LiveMonitor, s.Id.ToString(CultureInfo.InvariantCulture)),
                s.StartsAt <= now ? "Live" : null, s.StartsAt <= now ? HomeTone.Info : HomeTone.Neutral)).ToList(),
            "No sessions are assigned to you.");

        return new HomeDto(firstName, next, tasks, "No session is running now.",
            "Coming up", Upcoming(sessions, now, HomeDestination.LiveMonitor), "No sessions are assigned to you.", table);
    }

    private async Task<HomeDto> ForStudentAsync(string userId, string firstName, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var courseIds = await db.Courses.AsNoTracking().Where(c => c.Enrollments.Any(e => e.StudentId == userId)).Select(c => c.Id).ToListAsync(cancellationToken);
        var sessions = await LoadSessionsAsync(courseIds, cancellationToken);
        var extra = await db.Accommodations.AsNoTracking().Where(a => a.StudentId == userId).Select(a => (int?)a.ExtraTimePercent).SingleOrDefaultAsync(cancellationToken) ?? 0;
        var attempts = await db.Attempts.AsNoTracking().Where(a => a.StudentId == userId)
            .Select(a => new { a.ExamSessionId, a.Status }).ToListAsync(cancellationToken);
        var submitted = attempts.Where(a => a.Status == AttemptStatus.Submitted).Select(a => a.ExamSessionId).ToList();
        var started = attempts.Where(a => a.Status == AttemptStatus.InProgress).Select(a => a.ExamSessionId).ToList();
        var publishedExams = await db.Exams.AsNoTracking().Where(e => e.PublishedAt != null && courseIds.Contains(e.CourseId)).Select(e => e.ExamSessionId).ToListAsync(cancellationToken);
        var results = await db.ResultEntries.AsNoTracking().Where(r => r.StudentId == userId)
            .Join(db.ResultPublications, r => r.ExamSessionId, p => p.ExamSessionId, (r, p) => new { r.Id, r.ExamSessionId, r.Score, r.MaxScore, p.PublishedAt })
            .ToListAsync(cancellationToken);
        var latest = results.GroupBy(r => r.ExamSessionId).Select(g => g.MaxBy(r => r.Id)!).OrderByDescending(r => r.PublishedAt).ToList();
        var appeals = await db.Appeals.AsNoTracking().Where(a => a.StudentId == userId).Select(a => new { a.ExamSessionId, a.Status, a.DecidedAt }).ToListAsync(cancellationToken);

        var open = sessions.Where(s => s.StartsAt <= now && s.EndsAtWith(extra) > now && !submitted.Contains(s.Id) && publishedExams.Contains(s.Id)).OrderBy(s => s.StartsAt).ToList();
        var tasks = new List<HomeTask>();
        foreach (var session in open)
        {
            var minutesLeft = (session.EndsAtWith(extra) - now).TotalMinutes;
            tasks.Add(new HomeTask(1, started.Contains(session.Id) ? "Exam in progress" : "Exam open now",
                $"{session.Name} in {session.Room}. Your answers save automatically as you write.",
                $"Closes {KigaliTime.FormatTime(session.EndsAtWith(extra))}", minutesLeft <= 2 ? HomeTone.Danger : minutesLeft <= 10 ? HomeTone.Warning : HomeTone.Info,
                new HomeLink(HomeDestination.ExamRoom, session.Id.ToString(CultureInfo.InvariantCulture))));
        }

        var fresh = latest.Where(r => now - r.PublishedAt < TimeSpan.FromDays(7)).ToList();
        if (fresh.Count > 0)
        {
            tasks.Add(new HomeTask(fresh.Count, "New results", "Published this week. You can appeal a result you believe is wrong.",
                null, HomeTone.Success, new HomeLink(HomeDestination.MyResults), fresh.Any(r => now - r.PublishedAt < NewFor)));
        }

        var decided = appeals.Where(a => a.DecidedAt is { } at && now - at < TimeSpan.FromDays(14)).ToList();
        if (decided.Count > 0)
        {
            tasks.Add(new HomeTask(decided.Count, "Appeals decided", "Read the exam office's response on your results page.",
                null, HomeTone.Info, new HomeLink(HomeDestination.MyResults)));
        }

        var waitingAppeals = appeals.Count(a => a.Status == AppealStatus.Open);

        var upcoming = sessions.Where(s => s.StartsAt > now).OrderBy(s => s.StartsAt).ToList();
        var next = open.Count > 0
            ? started.Contains(open[0].Id)
                ? new HomeNextStep($"You have started {open[0].Name}. Your saved answers are waiting. It closes at {KigaliTime.FormatTime(open[0].EndsAtWith(extra))}.",
                    "Return to exam room", new HomeLink(HomeDestination.ExamRoom, open[0].Id.ToString(CultureInfo.InvariantCulture)))
                : new HomeNextStep($"{open[0].Name} is open now. It closes at {KigaliTime.FormatTime(open[0].EndsAtWith(extra))}.", "Open exam",
                new HomeLink(HomeDestination.ExamRoom, open[0].Id.ToString(CultureInfo.InvariantCulture)))
            : upcoming.Count > 0
                ? new HomeNextStep($"Your next exam is {upcoming[0].Name} on {Day(upcoming[0].StartsAt)} at {KigaliTime.FormatTime(upcoming[0].StartsAt)} in {upcoming[0].Room}.", null, null)
                : new HomeNextStep("You have no exams scheduled. New exams appear here as soon as the exam office schedules them.", null, null);

        var table = new HomeTable("Latest results",
            [new("Exam"), new("Mark", true), new("Grade")],
            latest.Take(5).Select(r =>
            {
                var session = sessions.Single(s => s.Id == r.ExamSessionId);
                var percentage = r.MaxScore == 0 ? 0 : decimal.Round(r.Score / r.MaxScore * 100, 1);
                var appeal = appeals.FirstOrDefault(a => a.ExamSessionId == r.ExamSessionId);
                return new HomeRow([session.Name, percentage.ToString("0.0", CultureInfo.InvariantCulture) + "%", GradeScale.GradeFor(percentage)],
                    new HomeLink(HomeDestination.MyResults), appeal is null ? null : appeal.Status == AppealStatus.Open ? "Appeal waiting" : "Appeal decided", HomeTone.Neutral);
            }).ToList(),
            "No results have been published to you yet.", new HomeLink(HomeDestination.MyResults), "All results");

        return new HomeDto(firstName, next, tasks, "Nothing needs you right now.",
            "Coming up", Upcoming(sessions.Where(s => !submitted.Contains(s.Id)).ToList(), now, HomeDestination.MyExams, showClassSize: false), "No exams are scheduled for your courses.", table,
            waitingAppeals > 0 ? $"{Plural(waitingAppeals, "appeal is", "appeals are")} with the exam office. Nothing is needed from you until it responds." : null);
    }

    private async Task<HomeDto> ForAdministratorAsync(string firstName, CancellationToken cancellationToken)
    {
        var courses = await db.Courses.AsNoTracking().OrderBy(c => c.Code)
            .Select(c => new { c.Id, c.Code, c.Title, Lecturers = c.Lecturers.Count, Students = c.Enrollments.Count }).ToListAsync(cancellationToken);
        var activity = await db.AuditEntries.AsNoTracking().OrderByDescending(a => a.OccurredAt).Take(6)
            .Select(a => new { a.OccurredAt, a.Action, a.UserName, a.Details }).ToListAsync(cancellationToken);

        var tasks = new List<HomeTask>();
        foreach (var course in courses.Where(c => c.Lecturers == 0))
        {
            tasks.Add(new HomeTask(1, "Course without a lecturer", $"{course.Code} {course.Title}. No one can write questions or build exams for it yet.",
                "No lecturer", HomeTone.Danger, new HomeLink(HomeDestination.CourseDetails, course.Id.ToString(CultureInfo.InvariantCulture))));
        }

        foreach (var course in courses.Where(c => c.Students == 0))
        {
            tasks.Add(new HomeTask(1, "Course with no students", $"{course.Code} {course.Title}. Enrol students so they can see its exams.",
                "No students", HomeTone.Warning, new HomeLink(HomeDestination.CourseDetails, course.Id.ToString(CultureInfo.InvariantCulture))));
        }

        var unassigned = courses.FirstOrDefault(c => c.Lecturers == 0);
        var next = unassigned is not null
            ? new HomeNextStep($"{unassigned.Code} {unassigned.Title} has no lecturer. Assign one so its questions and exams can be prepared.", "Assign lecturer",
                new HomeLink(HomeDestination.CourseDetails, unassigned.Id.ToString(CultureInfo.InvariantCulture)))
            : new HomeNextStep($"All {courses.Count} courses have a lecturer and enrolled students.", "Add course", new HomeLink(HomeDestination.Courses));

        var roleCounts = new List<HomeRow>();
        foreach (var role in Roles.All)
        {
            var members = await users.ListInRoleAsync(role, cancellationToken);
            roleCounts.Add(new HomeRow([RoleName(role), members.Count.ToString(CultureInfo.InvariantCulture)], new HomeLink(HomeDestination.Users, role)));
        }

        return new HomeDto(firstName, next, tasks, "Every course has a lecturer and enrolled students.",
            "Recent activity",
            activity.Select(a => new HomeEvent(a.OccurredAt, Humanize(a.Action), $"{a.Details ?? string.Empty} · {a.UserName}".Trim(' ', '·'), false, new HomeLink(HomeDestination.AuditLog), IsPast: true)).ToList(),
            "Nothing has been recorded yet.",
            new HomeTable("People", [new("Role"), new("Accounts", true)], roleCounts, "No accounts yet.", new HomeLink(HomeDestination.Users), "Manage users"));
    }

    private async Task<List<SessionFacts>> LoadSessionsAsync(IReadOnlyCollection<int>? courseIds, CancellationToken cancellationToken)
    {
        var query = db.ExamSessions.AsNoTracking();
        if (courseIds is not null) { query = query.Where(s => courseIds.Contains(s.CourseId)); }
        return await query.OrderBy(s => s.StartsAt).Select(s => new SessionFacts(
            s.Id, s.CourseId, s.Course!.Code + " " + s.Title, s.StartsAt, s.EndsAt, s.DurationMinutes, s.Room!.Name, s.Invigilators.Count, s.Course.Enrollments.Count))
            .ToListAsync(cancellationToken);
    }

    private static List<HomeEvent> Upcoming(IReadOnlyList<SessionFacts> sessions, DateTimeOffset now, HomeDestination? destination, bool showClassSize = true) =>
        sessions.Where(s => s.EndsAt > now).OrderBy(s => s.StartsAt).Take(5).Select(s => new HomeEvent(s.StartsAt, s.Name,
            $"{KigaliTime.FormatTime(s.StartsAt)} to {KigaliTime.FormatTime(s.EndsAt)} · {s.Room}" + (showClassSize ? $" · {Plural(s.Students, "student", "students")}" : string.Empty),
            s.StartsAt <= now, destination is { } d ? new HomeLink(d, s.Id.ToString(CultureInfo.InvariantCulture)) : null)).ToList();

    private static string Day(DateTimeOffset moment) => KigaliTime.FormatDay(moment);

    // Day and start time, so two sessions with the same name on the same day can be told apart.
    private static string When(DateTimeOffset moment) => $"{KigaliTime.FormatDay(moment)}, {KigaliTime.FormatTime(moment)}";

    private static string DaysUntil(DateTimeOffset moment, DateTimeOffset now)
    {
        var days = (int)Math.Ceiling((moment - now).TotalDays);
        return days <= 1 ? "1 day" : $"{days} days";
    }

    private static string Plural(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";

    private static string Shorten(string text) => text.Length <= 90 ? text : text[..87].TrimEnd() + "...";

    private static string TypeName(QuestionType type) => type switch
    {
        QuestionType.MultipleChoice => "Multiple choice",
        QuestionType.MultipleResponse => "Multiple response",
        QuestionType.TrueFalse => "True or false",
        QuestionType.FillInTheBlank => "Fill in the blank",
        QuestionType.ShortAnswer => "Short answer",
        _ => type.ToString(),
    };

    private static string RoleName(string role) => role switch
    {
        Roles.ExamOfficer => "Exam officers",
        _ => role + "s",
    };

    // Audit actions are stored as PascalCase verbs ("QuestionApproved"). Show them as words.
    private static string Humanize(string action) =>
        string.Concat(action.Select((c, i) => i > 0 && char.IsUpper(c) ? " " + char.ToLowerInvariant(c) : c.ToString()));

    private sealed record SessionFacts(int Id, int CourseId, string Name, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int DurationMinutes, string Room, int Invigilators, int Students)
    {
        public DateTimeOffset EndsAtWith(int extraTimePercent) => StartsAt.AddMinutes(DurationMinutes * (100 + extraTimePercent) / 100.0);
    }
}
