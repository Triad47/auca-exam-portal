using System.Text.Json;
using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.Grading;
using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Auditing;
using AucaExamPortal.Domain.Exams;
using AucaExamPortal.Domain.Grading;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Domain.Results;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Infrastructure.Identity;
using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AucaExamPortal.Infrastructure.Seeding;

// Development only. Puts a realistic semester of activity behind every role's pages: a class of students,
// question banks at every moderation stage, an exam open right now, essays waiting to be graded and appeals.
// Papers and submissions are written in the same shapes the exam room and grading services produce.
public sealed class DemoActivitySeeder(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    TimeProvider clock,
    ILogger<DemoActivitySeeder> logger)
{
    private const string LiveSessionTitle = "Practice test";

    private static readonly (string Name, string Number)[] Classmates =
    [
        ("Eric Mugisha", "25124"), ("Diane Uwimana", "25125"), ("Kevin Ndayisaba", "25126"), ("Claudine Mukeshimana", "25127"),
        ("Olivier Habimana", "25128"), ("Sandrine Ingabire", "25129"), ("Patrick Nshimiyimana", "25130"), ("Josiane Uwase", "25131"),
        ("Yves Niyigena", "25132"), ("Divine Umutoni", "25133"), ("Emmanuel Hakizimana", "25134"), ("Ange Mutoni", "25135"),
        ("Fabrice Iradukunda", "25136"), ("Clarisse Nyirahabimana", "25137"), ("Thierry Mugabo", "25138"), ("Grace Uwera", "25139"),
        ("Jean Paul Twizeyimana", "25140"), ("Aimee Kayitesi", "25141"), ("Didier Bizimana", "25142"), ("Esperance Mukamana", "25143"),
        ("Samuel Ndikumana", "25144"), ("Liliane Umuhoza", "25145"), ("Christian Manzi", "25146"), ("Nadine Uwamahoro", "25147"),
    ];

    private readonly Random _random = new(2111);

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (!await db.Questions.AnyAsync(cancellationToken))
        {
            await SeedSemesterAsync(cancellationToken);
        }

        await EnsureOpenSessionAsync(cancellationToken);
    }

    private async Task SeedSemesterAsync(CancellationToken cancellationToken)
    {
        var people = await LoadPeopleAsync();
        var students = await SeedStudentsAsync(cancellationToken);
        var allStudents = students.Prepend(people.Student).ToList();
        var now = clock.GetUtcNow();
        var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);

        var programming = await db.Courses.Include(c => c.Enrollments).SingleAsync(c => c.Code == "SENG 2111", cancellationToken);
        var web = await db.Courses.Include(c => c.Enrollments).SingleAsync(c => c.Code == "SENG 3215", cancellationToken);
        var databases = await db.Courses.Include(c => c.Enrollments).SingleAsync(c => c.Code == "INSY 2312", cancellationToken);
        foreach (var student in students)
        {
            programming.Enroll(student, now.AddDays(-60));
            web.Enroll(student, now.AddDays(-60));
        }

        foreach (var student in students.Take(10))
        {
            databases.Enroll(student, now.AddDays(-60));
        }

        await db.SaveChangesAsync(cancellationToken);

        var programmingQuestions = await SeedQuestionsAsync(programming.Id, ProgrammingQuestions, people.Lecturer, now.AddDays(-40), cancellationToken);
        await SeedQuestionsAsync(web.Id, WebQuestions, people.Lecturer, now.AddDays(-35), cancellationToken);

        var lab = await db.Rooms.SingleAsync(r => r.Name == "Computer Lab 3", cancellationToken);
        var hall = await db.Rooms.SingleAsync(r => r.Name == "Main Hall", cancellationToken);

        // A quiz two days ago: every paper submitted, objective answers marked, eight essays graded and twelve still waiting.
        var quiz = new ExamSession(programming.Id, "Quiz 2", today.AddDays(-2).AddHours(7), 60, lab.Id);
        db.ExamSessions.Add(quiz);
        await db.SaveChangesAsync(cancellationToken);
        quiz.AssignInvigilator(people.Invigilator);
        db.ExamIntegrityPolicies.Add(ExamIntegrityPolicy.CreateLow(quiz.Id));
        var quizContent = await PublishExamAsync(quiz, "Quiz 2", programmingQuestions, quiz.StartsAt.AddDays(-3), cancellationToken);
        var gradedCount = 0;
        foreach (var student in allStudents.Take(20))
        {
            var paper = await AddPaperAsync(quiz, quizContent, student, cancellationToken);
            var submission = await SubmitAsync(quiz, paper, student, quiz.StartsAt.AddMinutes(_random.Next(35, 58)), cancellationToken);
            if (student != people.Student && gradedCount < 8)
            {
                gradedCount++;
                await GradeAndRecordAsync(submission, paper, people.Lecturer, quiz.StartsAt.AddDays(1), cancellationToken);
            }
        }

        // The upcoming final already has a draft exam, so the lecturer's next job is to finish and publish it.
        var final = await db.ExamSessions.SingleAsync(s => s.CourseId == programming.Id && s.Title == "Final exam", cancellationToken);
        db.ExamIntegrityPolicies.Add(ExamIntegrityPolicy.CreateHigh(final.Id));
        var draft = new Exam(final.Id, programming.Id, "Final exam");
        db.Exams.Add(draft);
        await db.SaveChangesAsync(cancellationToken);
        draft.AddSection("Part A: Concepts");
        await db.SaveChangesAsync(cancellationToken);
        foreach (var question in programmingQuestions.Where(q => q.Content.Type != QuestionType.Essay).Take(4))
        {
            draft.Sections.Single().Questions.Add(new ExamSectionQuestion(draft.Sections.Single().Id, question.Id));
        }

        var webFinal = new ExamSession(web.Id, "Final exam", today.AddDays(12).AddHours(7), 120, lab.Id);
        db.ExamSessions.Add(webFinal);
        await db.SaveChangesAsync(cancellationToken);
        webFinal.AssignInvigilator(people.Invigilator);

        await SeedMidtermResultsAndAppealsAsync(programming.Id, students, people, cancellationToken);

        db.Accommodations.Add(new Accommodation(students[3], 25, "Student support office reference SSO-2026-014"));
        db.Accommodations.Add(new Accommodation(students[9], 50, "Student support office reference SSO-2026-021"));

        SeedAuditTrail(people, now);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded demo semester activity for {StudentCount} students", allStudents.Count);
    }

    // Development databases outlive the day they were seeded, so a fresh session opens whenever none is running.
    private async Task EnsureOpenSessionAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var sessions = await db.ExamSessions.AsNoTracking().Where(s => s.StartsAt <= now).ToListAsync(cancellationToken);
        // At most one demo practice test a day: restarting the app during development must not fill every list with copies.
        if (sessions.Any(s => s.StartsAt.AddMinutes(s.DurationMinutes) > now)
            || sessions.Any(s => s.Title == LiveSessionTitle && s.StartsAt > now.AddDays(-1))
            || !await db.Questions.AnyAsync(cancellationToken))
        {
            return;
        }

        var people = await LoadPeopleAsync();
        var web = await db.Courses.Include(c => c.Enrollments).SingleAsync(c => c.Code == "SENG 3215", cancellationToken);
        var lab = await db.Rooms.SingleAsync(r => r.Name == "Computer Lab 3", cancellationToken);
        var startsAt = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute / 5 * 5, 0, TimeSpan.Zero).AddMinutes(-20);
        var session = new ExamSession(web.Id, LiveSessionTitle, startsAt, 120, lab.Id);
        db.ExamSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        session.AssignInvigilator(people.Invigilator);
        db.ExamIntegrityPolicies.Add(ExamIntegrityPolicy.CreateMedium(session.Id));

        var approved = await LoadApprovedAsync(web.Id, cancellationToken);
        var content = await PublishExamAsync(session, LiveSessionTitle, approved, startsAt.AddDays(-2), cancellationToken);

        // Most of the class is writing, three have finished, and the demo student has not started so they can enter.
        var classmates = web.Enrollments.Select(e => e.StudentId).Where(id => id != people.Student).ToList();
        var index = 0;
        foreach (var student in classmates.Take(17))
        {
            var paper = await AddPaperAsync(session, content, student, cancellationToken);
            var attempt = new Attempt(session.Id, student, paper.Id, Guid.NewGuid().ToString("N"), startsAt.AddMinutes(_random.Next(0, 6)), "10.20.3." + (20 + index));
            db.Attempts.Add(attempt);
            await db.SaveChangesAsync(cancellationToken);
            var snapshot = Read(paper);
            foreach (var question in snapshot.Sections.SelectMany(s => s.Questions).Take(_random.Next(2, 7)))
            {
                var answer = AnswerFor(question, 0.7);
                attempt.RecordAnswer(question.Id, answer.OptionIds, answer.Text, startsAt.AddMinutes(_random.Next(3, 19)));
            }

            if (index < 3)
            {
                await SubmitAsync(session, paper, student, now.AddMinutes(-_random.Next(1, 8)), cancellationToken, attempt);
            }
            else if (index is 4 or 7)
            {
                db.IntegrityEvents.Add(new IntegrityEvent(session.Id, student, attempt.Id, IntegrityEventType.TabSwitched, now.AddMinutes(-9), "Left the exam tab for 14 seconds."));
                db.IntegrityEvents.Add(new IntegrityEvent(session.Id, student, attempt.Id, IntegrityEventType.TabSwitched, now.AddMinutes(-4), "Left the exam tab for 6 seconds."));
            }
            else if (index == 9)
            {
                var flag = new IntegrityEvent(session.Id, student, attempt.Id, IntegrityEventType.CopyPasteAttempted, now.AddMinutes(-12), "Tried to paste text into question 3.");
                flag.MarkReviewed(people.Invigilator, now.AddMinutes(-10), "Student says they pasted their own earlier sentence. No action.");
                db.IntegrityEvents.Add(flag);
            }

            index++;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Opened demo session {Title} for {Course}", LiveSessionTitle, web.Code);
    }

    private async Task<List<string>> SeedStudentsAsync(CancellationToken cancellationToken)
    {
        var ids = new List<string>();
        foreach (var (name, number) in Classmates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var email = $"s{number}@auca.ac.rw";
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = name, StudentNumber = number };
                var created = await userManager.CreateAsync(user, "Student@123");
                if (!created.Succeeded)
                {
                    throw new InvalidOperationException($"Could not seed {email}: {string.Join(" ", created.Errors.Select(e => e.Description))}");
                }

                await userManager.AddToRoleAsync(user, Roles.Student);
            }

            ids.Add(user.Id);
        }

        return ids;
    }

    private async Task<List<ApprovedQuestionDto>> SeedQuestionsAsync(
        int courseId, IReadOnlyList<SeedQuestion> definitions, string lecturerId, DateTimeOffset createdAt, CancellationToken cancellationToken)
    {
        foreach (var definition in definitions)
        {
            var request = definition.Request with { CourseId = courseId };
            var question = new Question(courseId, request.Text, request.Type, request.Topic, request.Difficulty, request.Marks, lecturerId, createdAt);
            foreach (var option in request.Options) { question.AddOption(option.Text, option.IsCorrect); }
            foreach (var answer in request.AcceptedAnswers) { question.AddAcceptedAnswer(answer); }
            if (request.NumericAnswer is { } numeric) { question.SetNumericAnswer(numeric, request.NumericTolerance ?? 0); }
            if (request.TrueFalseAnswer is { } truth) { question.SetTrueFalseAnswer(truth); }
            if (request.MarkingGuidance is { } guidance) { question.SetMarkingGuidance(guidance); }
            foreach (var criterion in request.Rubric) { question.AddRubricCriterion(criterion.Description, criterion.Marks); }

            if (definition.Status != QuestionStatus.Draft) { question.Submit(); }
            if (definition.Status == QuestionStatus.Approved) { question.Approve(); }
            if (definition.Status == QuestionStatus.Returned) { question.Return(definition.ReturnComment!); }
            db.Questions.Add(question);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await LoadApprovedAsync(courseId, cancellationToken);
    }

    private async Task<List<ApprovedQuestionDto>> LoadApprovedAsync(int courseId, CancellationToken cancellationToken)
    {
        return await db.Questions.AsNoTracking()
            .Where(q => q.CourseId == courseId && q.Status == QuestionStatus.Approved).OrderBy(q => q.Id)
            .Select(q => new ApprovedQuestionDto(q.Id, new SaveQuestionRequest(q.CourseId, q.Text, q.Type, q.Topic, q.Difficulty, q.Marks,
                q.Options.OrderBy(o => o.DisplayOrder).Select(o => new QuestionOptionRequest(o.Text, o.IsCorrect)).ToList(),
                q.AcceptedAnswers.OrderBy(a => a.Id).Select(a => a.Text).ToList(), q.NumericAnswer, q.NumericTolerance,
                q.TrueFalseAnswer, q.MarkingGuidance,
                q.Rubric.OrderBy(c => c.DisplayOrder).Select(c => new RubricCriterionRequest(c.Description, c.Marks)).ToList())))
            .ToListAsync(cancellationToken);
    }

    private async Task<PublishedExamContent> PublishExamAsync(
        ExamSession session, string title, IReadOnlyList<ApprovedQuestionDto> approved, DateTimeOffset publishedAt, CancellationToken cancellationToken)
    {
        var objective = approved.Where(q => q.Content.Type != QuestionType.Essay).Take(7).ToList();
        var essays = approved.Where(q => q.Content.Type == QuestionType.Essay).Take(1).ToList();
        var exam = new Exam(session.Id, session.CourseId, title);
        db.Exams.Add(exam);
        await db.SaveChangesAsync(cancellationToken);
        exam.AddSection("Part A: Objective questions");
        exam.AddSection("Part B: Written answer");
        await db.SaveChangesAsync(cancellationToken);
        var sections = exam.Sections.OrderBy(s => s.DisplayOrder).ToList();
        foreach (var question in objective) { sections[0].Questions.Add(new ExamSectionQuestion(sections[0].Id, question.Id)); }
        foreach (var question in essays) { sections[1].Questions.Add(new ExamSectionQuestion(sections[1].Id, question.Id)); }

        var content = new PublishedExamContent(
        [
            new PublishedSection(sections[0].Title, objective, []),
            new PublishedSection(sections[1].Title, essays, []),
        ]);
        exam.Publish(JsonSerializer.Serialize(content), publishedAt);
        await db.SaveChangesAsync(cancellationToken);
        return content;
    }

    private async Task<ExamPaper> AddPaperAsync(ExamSession session, PublishedExamContent content, string studentId, CancellationToken cancellationToken)
    {
        var exam = await db.Exams.SingleAsync(e => e.ExamSessionId == session.Id, cancellationToken);
        var snapshot = new PaperSnapshot(content.Sections.Select(section => new PaperSectionSnapshot(section.Title,
            Shuffle(section.FixedQuestions).Select(q => new PaperQuestionSnapshot(Guid.NewGuid(), q.Id, q.Content,
                Shuffle(q.Content.Options).Select(o => new PaperOptionSnapshot(Guid.NewGuid(), o.Text, o.IsCorrect)).ToList())).ToList())).ToList());
        var paper = new ExamPaper(exam.Id, session.Id, session.CourseId, studentId, JsonSerializer.Serialize(snapshot), session.StartsAt.AddMinutes(1));
        db.ExamPapers.Add(paper);
        await db.SaveChangesAsync(cancellationToken);
        return paper;
    }

    private async Task<GradingSubmission> SubmitAsync(
        ExamSession session, ExamPaper paper, string studentId, DateTimeOffset submittedAt, CancellationToken cancellationToken, Attempt? attempt = null)
    {
        var snapshot = Read(paper);
        var questions = snapshot.Sections.SelectMany(s => s.Questions).ToList();
        var skill = 0.45 + _random.NextDouble() * 0.5;
        var answers = questions.Select(q => AnswerFor(q, skill)).ToList();

        if (attempt is null)
        {
            attempt = new Attempt(session.Id, studentId, paper.Id, Guid.NewGuid().ToString("N"), session.StartsAt.AddMinutes(2));
            db.Attempts.Add(attempt);
            await db.SaveChangesAsync(cancellationToken);
        }

        foreach (var answer in answers)
        {
            attempt.RecordAnswer(answer.QuestionId, answer.OptionIds, answer.Text, submittedAt.AddMinutes(-1));
        }

        attempt.Submit(AttemptService.GenerateSubmissionReference(attempt.Id), submittedAt);

        var submission = new GradingSubmission(paper.Id, session.Id, session.CourseId, studentId, JsonSerializer.Serialize(answers), submittedAt);
        foreach (var question in questions)
        {
            var answer = answers.Single(a => a.QuestionId == question.Id);
            submission.Grades.Add(new QuestionGrade(paper.Id, question.Id, question.Content.Type, question.Content.Marks, ObjectiveGrader.Grade(question, answer)));
        }

        db.GradingSubmissions.Add(submission);
        await db.SaveChangesAsync(cancellationToken);
        return submission;
    }

    private async Task GradeAndRecordAsync(GradingSubmission submission, ExamPaper paper, string lecturerId, DateTimeOffset gradedAt, CancellationToken cancellationToken)
    {
        var essays = Read(paper).Sections.SelectMany(s => s.Questions).Where(q => q.Content.Type == QuestionType.Essay).ToDictionary(q => q.Id);
        foreach (var grade in submission.Grades.Where(g => g.Score is null))
        {
            var rubric = essays[grade.PaperQuestionId].Content.Rubric;
            var scores = rubric.Select((criterion, i) => new CriterionScoreRequest(i, Math.Round(criterion.Marks * (decimal)(0.5 + _random.NextDouble() * 0.5)))).ToList();
            grade.GradeEssay(scores.Sum(s => s.Score), JsonSerializer.Serialize(scores), "Clear structure. Support each point with a short code example.");
        }

        submission.Record(gradedAt);
        await AppendResultAsync(submission.ExamSessionId, submission.StudentId,
            submission.Grades.Sum(g => g.Score ?? 0), submission.Grades.Sum(g => g.MaxScore), gradedAt, lecturerId, cancellationToken);
    }

    private async Task SeedMidtermResultsAndAppealsAsync(int courseId, IReadOnlyList<string> students, People people, CancellationToken cancellationToken)
    {
        var midterm = await db.ExamSessions.SingleAsync(s => s.CourseId == courseId && s.Title == "Midterm exam", cancellationToken);
        var recordedAt = midterm.StartsAt.AddDays(4);
        foreach (var student in students.Take(18))
        {
            await AppendResultAsync(midterm.Id, student, _random.Next(41, 95), 100, recordedAt, people.Lecturer, cancellationToken);
        }

        var decided = new Appeal(midterm.Id, students[2], "Question 6 accepted only one spelling of the keyword. I wrote the same keyword in capitals.", recordedAt.AddDays(2));
        decided.Decide(false, "Answers are compared without regard to capitals, and question 6 was marked correctly. The mark stands.", people.Officer, recordedAt.AddDays(4));
        db.Appeals.AddRange(
            decided,
            new Appeal(midterm.Id, students[5], "My essay on interfaces received 4 of 10, but the rubric criteria for examples appear fully met. Please review question 8.", clock.GetUtcNow().AddDays(-2)),
            new Appeal(midterm.Id, students[11], "I believe my numeric answer of 4 bytes for question 5 was marked wrong. Please check it against the answer key.", clock.GetUtcNow().AddDays(-1)));
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task AppendResultAsync(
        int sessionId, string studentId, decimal score, decimal maxScore, DateTimeOffset recordedAt, string recordedById, CancellationToken cancellationToken)
    {
        var previousHash = await db.ResultEntries.OrderByDescending(r => r.Id).Select(r => r.Hash).FirstOrDefaultAsync(cancellationToken)
            ?? ResultChain.GenesisHash;
        db.ResultEntries.Add(new ResultEntry(previousHash, sessionId, studentId, score, maxScore, recordedAt, recordedById, "Graded"));
        await db.SaveChangesAsync(cancellationToken);
    }

    private void SeedAuditTrail(People people, DateTimeOffset now)
    {
        (int DaysAgo, string UserId, string UserName, string Action, string Entity, string Details)[] entries =
        [
            (40, people.Lecturer, "lecturer@auca.ac.rw", "QuestionSubmitted", "Question", "Submitted 12 questions for moderation in SENG 2111"),
            (38, people.Moderator, "moderator@auca.ac.rw", "QuestionApproved", "Question", "Approved 10 questions in SENG 2111"),
            (37, people.Moderator, "moderator@auca.ac.rw", "QuestionReturned", "Question", "Returned 2 questions in SENG 2111 with comments"),
            (21, people.Officer, "officer@auca.ac.rw", "SessionCreated", "ExamSession", "Scheduled SENG 2111 Quiz 2 in Computer Lab 3"),
            (14, people.Officer, "officer@auca.ac.rw", "IntegrityPolicyChanged", "ExamIntegrityPolicy", "Set SENG 2111 Final exam to High"),
            (9, people.Officer, "officer@auca.ac.rw", "ResultsPublished", "ExamSession", "Published SENG 2111 Midterm exam results"),
            (6, people.Officer, "officer@auca.ac.rw", "AccommodationSet", "Accommodation", "Gave student 25127 25 percent extra time"),
            (5, people.Lecturer, "lecturer@auca.ac.rw", "ExamPublished", "Exam", "Published SENG 2111 Quiz 2"),
            (1, people.Lecturer, "lecturer@auca.ac.rw", "GradingFinalized", "GradingSubmission", "Recorded 8 Quiz 2 totals"),
            (1, people.Officer, "officer@auca.ac.rw", "AppealDecided", "Appeal", "Dismissed an appeal on SENG 2111 Midterm exam"),
        ];

        foreach (var entry in entries)
        {
            db.AuditEntries.Add(new AuditEntry(now.AddDays(-entry.DaysAgo).AddHours(-_random.Next(1, 8)),
                entry.UserId, entry.UserName, entry.Action, entry.Entity, _random.Next(1, 60).ToString(), entry.Details));
        }
    }

    private PaperAnswerDto AnswerFor(PaperQuestionSnapshot question, double skill)
    {
        var right = _random.NextDouble() < skill;
        var content = question.Content;
        return content.Type switch
        {
            QuestionType.MultipleChoice => new(question.Id,
                [question.Options.Where(o => o.IsCorrect == right).OrderBy(_ => _random.Next()).First().Id], null),
            QuestionType.MultipleResponse => new(question.Id,
                question.Options.Where(o => right ? o.IsCorrect : _random.NextDouble() < 0.5).Select(o => o.Id).DefaultIfEmpty(question.Options[0].Id).ToList(), null),
            QuestionType.TrueFalse => new(question.Id, [], (right ? content.TrueFalseAnswer!.Value : !content.TrueFalseAnswer!.Value).ToString()),
            QuestionType.Numeric => new(question.Id, [], (right ? content.NumericAnswer!.Value : content.NumericAnswer!.Value + 2).ToString(System.Globalization.CultureInfo.InvariantCulture)),
            QuestionType.FillInTheBlank or QuestionType.ShortAnswer => new(question.Id, [], right ? content.AcceptedAnswers[0] : "not sure"),
            QuestionType.Essay => new(question.Id, [], EssayAnswers[_random.Next(EssayAnswers.Length)]),
            _ => new(question.Id, [], null),
        };
    }

    private IReadOnlyList<T> Shuffle<T>(IReadOnlyList<T> values) => values.OrderBy(_ => _random.Next()).ToList();

    private static PaperSnapshot Read(ExamPaper paper) => JsonSerializer.Deserialize<PaperSnapshot>(paper.SnapshotJson)!;

    private async Task<People> LoadPeopleAsync()
    {
        async Task<string> IdOf(string email) => (await userManager.FindByEmailAsync(email))!.Id;
        return new People(await IdOf("lecturer@auca.ac.rw"), await IdOf("moderator@auca.ac.rw"), await IdOf("officer@auca.ac.rw"),
            await IdOf("invigilator@auca.ac.rw"), await IdOf("student@auca.ac.rw"));
    }

    private sealed record People(string Lecturer, string Moderator, string Officer, string Invigilator, string Student);

    private sealed record SeedQuestion(SaveQuestionRequest Request, QuestionStatus Status, string? ReturnComment = null);

    private static readonly string[] EssayAnswers =
    [
        "An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability.",
        "Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class.",
        "Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation.",
        "I think interfaces are like abstract classes without code. Use interfaces most of the time.",
    ];

    private static SeedQuestion Choice(string text, string topic, QuestionDifficulty difficulty, decimal marks, string[] options, int correct, QuestionStatus status = QuestionStatus.Approved, string? comment = null) =>
        new(new SaveQuestionRequest(0, text, QuestionType.MultipleChoice, topic, difficulty, marks,
            options.Select((o, i) => new QuestionOptionRequest(o, i == correct)).ToList(), [], null, null, null, null, []), status, comment);

    private static SeedQuestion Multiple(string text, string topic, decimal marks, string[] options, int[] correct, QuestionStatus status = QuestionStatus.Approved) =>
        new(new SaveQuestionRequest(0, text, QuestionType.MultipleResponse, topic, QuestionDifficulty.Medium, marks,
            options.Select((o, i) => new QuestionOptionRequest(o, correct.Contains(i))).ToList(), [], null, null, null, null, []), status);

    private static SeedQuestion TrueFalse(string text, string topic, bool answer, QuestionStatus status = QuestionStatus.Approved) =>
        new(new SaveQuestionRequest(0, text, QuestionType.TrueFalse, topic, QuestionDifficulty.Easy, 1, [], [], null, null, answer, null, []), status);

    private static SeedQuestion Typed(QuestionType type, string text, string topic, string[] accepted, QuestionStatus status = QuestionStatus.Approved, string? comment = null) =>
        new(new SaveQuestionRequest(0, text, type, topic, QuestionDifficulty.Easy, 2, [], accepted, null, null, null, null, []), status, comment);

    private static SeedQuestion Number(string text, string topic, decimal answer, decimal tolerance) =>
        new(new SaveQuestionRequest(0, text, QuestionType.Numeric, topic, QuestionDifficulty.Medium, 2, [], [], answer, tolerance, null, null, []), QuestionStatus.Approved);

    private static SeedQuestion Essay(string text, string topic, string guidance, (string, decimal)[] rubric, QuestionStatus status = QuestionStatus.Approved) =>
        new(new SaveQuestionRequest(0, text, QuestionType.Essay, topic, QuestionDifficulty.Hard, rubric.Sum(r => r.Item2), [], [], null, null, null, guidance,
            rubric.Select(r => new RubricCriterionRequest(r.Item1, r.Item2)).ToList()), status);

    private static readonly SeedQuestion[] ProgrammingQuestions =
    [
        Choice("Which principle keeps an object's internal state private and exposes it only through methods?", "Encapsulation", QuestionDifficulty.Easy, 2,
            ["Encapsulation", "Inheritance", "Polymorphism", "Composition"], 0),
        Choice("What does marking a method virtual allow in C#?", "Inheritance", QuestionDifficulty.Medium, 2,
            ["A derived class can override it", "It runs on a separate thread", "It cannot be called from outside the class", "It is compiled only once"], 0),
        TrueFalse("A C# class can inherit from more than one base class.", "Inheritance", false),
        Multiple("Which of these are value types in C#?", "Types", 3, ["int", "struct", "string", "A class instance"], [0, 1]),
        Number("How many bytes does a C# int occupy?", "Types", 4, 0),
        Typed(QuestionType.FillInTheBlank, "The keyword used to call a base class constructor in C# is ____.", "Inheritance", ["base"]),
        Typed(QuestionType.ShortAnswer, "Name the design pattern that ensures a class has only one instance.", "Design patterns", ["Singleton"]),
        Choice("Which feature lets one method name behave differently depending on the object's runtime type?", "Polymorphism", QuestionDifficulty.Medium, 2,
            ["Polymorphism", "Encapsulation", "Boxing", "Serialization"], 0),
        TrueFalse("From C# 8, an interface can contain a default method implementation.", "Interfaces", true),
        Essay("Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.", "Interfaces",
            "Full marks need correct definitions, at least two real differences and one fitting example for each choice.",
            [("Correct definitions of both", 4m), ("Differences explained", 3m), ("A fitting example for each", 3m)]),
        Choice("Which SOLID principle says a class should have only one reason to change?", "Design principles", QuestionDifficulty.Medium, 2,
            ["Single responsibility", "Open closed", "Liskov substitution", "Dependency inversion"], 0, QuestionStatus.Submitted),
        Essay("Describe the open closed principle and show how an interface helps a payment module follow it.", "Design principles",
            "Look for a correct statement of the principle and a concrete extension that needs no change to existing code.",
            [("States the principle correctly", 4m), ("Concrete example with an interface", 6m)], QuestionStatus.Submitted),
        TrueFalse("A sealed class can be used as a base class.", "Inheritance", false, QuestionStatus.Submitted),
        Choice("Which keyword prevents a method from being overridden further?", "Inheritance", QuestionDifficulty.Hard, 2,
            ["sealed", "static", "readonly", "override"], 0, QuestionStatus.Returned,
            "Option C can be read as correct for fields. Reword option C or make this a multiple response question."),
        Typed(QuestionType.ShortAnswer, "What keyword replaces an inherited virtual method in a derived class?", "Polymorphism", ["override"],
            QuestionStatus.Returned, "Also accept overriding as an answer, since students often write the noun."),
        Choice("What is the default access modifier for a class member in C#?", "Encapsulation", QuestionDifficulty.Easy, 1,
            ["private", "public", "internal", "protected"], 0, QuestionStatus.Draft),
    ];

    private static readonly SeedQuestion[] WebQuestions =
    [
        Choice("Which HTTP status code means the requested resource was not found?", "HTTP", QuestionDifficulty.Easy, 1, ["404", "200", "301", "500"], 0),
        TrueFalse("HTTP is a stateless protocol.", "HTTP", true),
        Multiple("Which HTTP methods should be idempotent?", "HTTP", 3, ["GET", "PUT", "DELETE", "POST"], [0, 1, 2]),
        Number("What is the default port for HTTPS?", "HTTP", 443, 0),
        Typed(QuestionType.FillInTheBlank, "The CSS property that sets the space between an element's content and its border is ____.", "CSS", ["padding"]),
        Typed(QuestionType.ShortAnswer, "What does CORS stand for?", "Security", ["Cross-Origin Resource Sharing", "Cross Origin Resource Sharing"]),
        Choice("Which HTML element best marks up a site's main navigation?", "HTML", QuestionDifficulty.Easy, 1, ["nav", "div", "section", "menu"], 0),
        Essay("Describe how you would protect a login form against cross-site request forgery.", "Security",
            "Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.",
            [("Explains the attack", 3m), ("Token based defence", 4m), ("Cookie settings", 3m)]),
        Choice("Which architectural style uses resources identified by URLs and standard HTTP methods?", "APIs", QuestionDifficulty.Medium, 2,
            ["REST", "SOAP", "RPC", "GraphQL"], 0, QuestionStatus.Submitted),
        TrueFalse("A cookie marked HttpOnly can be read by JavaScript.", "Security", false, QuestionStatus.Submitted),
    ];
}
