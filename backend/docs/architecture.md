# Architecture and data flow

This page shows how the portal is put together and where data goes, from a lecturer writing a question to a transcript being checked. Read it before you work on a feature you have not touched yet. The rules that keep this shape are in [CONTRIBUTING.md](../CONTRIBUTING.md#3-architecture-rules), and the service contracts between features are in [integration.md](integration.md).

## The server

The portal is one ASP.NET Core application next to one SQL Server database ([decision 1](decisions/0001-modular-monolith.md)). There is no separate API, no message queue and no cache server. Pages are rendered on the server; JavaScript is only used where a page has to react without reloading, such as the exam room and the live monitor.

```mermaid
flowchart LR
    subgraph Browsers
        S[Student<br/>exam room]
        I[Invigilator<br/>live monitor]
        O[Staff<br/>other pages]
        P[Anyone<br/>transcript check]
    end

    subgraph Server["Server (one container)"]
        RP[Reverse proxy<br/>HTTPS]
        subgraph App["ASP.NET Core app"]
            RZ[Razor Pages]
            HUB[SignalR hub<br/>/hubs/exam-monitoring]
            W1[Expired attempt worker<br/>every 15 s]
            W2[Email outbox worker<br/>every 30 s]
        end
    end

    DB[(SQL Server<br/>auca_exam_portal)]
    SMTP[SMTP server]

    S & O & P -- HTTPS requests --> RP
    S & I -- WebSocket --> RP
    RP --> RZ
    RP --> HUB
    RZ --> DB
    HUB --> DB
    W1 --> DB
    W1 -- time is up --> HUB
    W2 --> DB
    W2 --> SMTP
```

| Part | What it does | Where |
| --- | --- | --- |
| Razor Pages | Every screen. One PageModel per page, which calls one Application service | `src/AucaExamPortal.Web/Pages` |
| SignalR hub | Live link between students in an exam and their invigilator: status, flags, warnings, extra time | `Web/Hubs/ExamMonitoringHub.cs` |
| Expired attempt worker | Submits attempts whose time ran out, even if the student closed the browser, and tells the monitor | `Web/ExpiredAttemptWorker.cs` |
| Email outbox worker | Sends queued emails. Pages never wait for email | `Infrastructure/Email/EmailOutboxWorker.cs` |
| SQL Server | Every piece of data, including sign in, audit log and the email queue | `Infrastructure/Persistence` |
| Sign in protection | Five wrong passwords for one account from one network pause it there for 10 minutes; twenty from anywhere lock the account; 50 failed sign ins from one network address within 15 minutes pause sign in from there; transcript checks are rate limited | `Infrastructure/DependencyInjection.cs`, `Web/Identity/PortalSignIn.cs`, `Web/Identity/FailedSignInLimiter.cs`, `Web/RateLimits.cs` |

On start the app applies database migrations and adds missing roles. In Development it also fills the database with demo data ([accounts.md](accounts.md)).

## The code layers

```mermaid
flowchart LR
    Web --> Application --> Domain
    Web --> Infrastructure
    Infrastructure --> Application
```

| Layer | Holds | Knows about |
| --- | --- | --- |
| **Domain** | Entities and their rules: an exam session cannot end before it starts, a result entry carries the hash of the one before it | Nothing else |
| **Application** | One service per feature (`ExamService`, `AttemptService`, `GradingService`, `ResultService` and so on). Checks who is signed in and what they may do, then loads, changes and saves entities | Domain, plus two small interfaces: `IAppDbContext` and `ICurrentUser` |
| **Infrastructure** | Entity Framework and SQL Server, Identity, email, PDF rendering, demo data | Application and Domain |
| **Web** | Pages, the SignalR hub, background workers, `Program.cs` | Application. Infrastructure is only registered in `Program.cs` |

## What happens when someone selects a button

Every form in the portal follows the same path. Saving a new course is a typical example:

```mermaid
sequenceDiagram
    actor U as Administrator
    participant P as Create.cshtml.cs<br/>(PageModel)
    participant S as CourseService<br/>(Application)
    participant D as Course<br/>(Domain)
    participant DB as SQL Server

    U->>P: POST form (with anti forgery token)
    P->>P: Check the form fields
    P->>S: CreateAsync(input)
    S->>S: Check role and duplicates
    S->>D: new Course(...)
    D-->>S: Rules checked
    S->>DB: Save course and audit log entry
    S-->>P: Result (success or a message)
    P-->>U: Redirect with "Course added", or the form again with how to fix it
```

Services return a `Result` instead of throwing for problems a person can fix, so the page can show a clear message. Important actions add an entry to the audit log in the same save.

## Data flow through an exam

This is the whole life of an exam, from question to transcript.

```mermaid
flowchart TD
    A[Lecturer writes questions<br/>QuestionBankService] --> B[Moderator approves<br/>QuestionModerationService]
    C[Exam officer schedules a session<br/>ScheduleService] --> D
    B --> D[Lecturer builds and publishes the exam<br/>ExamService]
    D --> E[Student opens the exam<br/>ExamPaperService makes their own paper]
    E --> F[Student answers<br/>AttemptService autosaves each answer]
    F -- flags --> G[Invigilator sees them live<br/>SignalR hub]
    F --> H[Submit, or the worker submits at time up]
    H --> J[Objective questions marked at once<br/>GradingService]
    J --> K[Lecturer marks essays and records totals<br/>GradingService.FinalizeAsync]
    K --> L[Marks added to the results record<br/>ResultService, hash chained]
    L --> M[Exam officer publishes<br/>email sent through the outbox]
    M --> N[Student sees results, may appeal<br/>AppealService]
    N -- upheld --> L
    M --> Q[Student creates a transcript<br/>TranscriptService, PDF with QR code]
    Q --> R[Anyone checks it at /Verify]
```

### 1. Questions and exams

* A lecturer writes questions for a course. They stay drafts until a moderator approves them; a rejected question goes back with the moderator's note.
* The exam officer schedules a **session**: course, start time, duration, room, invigilators and integrity level.
* The lecturer builds an **exam** for that session from approved questions and publishes it. Publishing copies the question text and answer keys, so later edits to the question bank cannot change an exam that is already out.

### 2. In the exam room

```mermaid
sequenceDiagram
    actor St as Student browser
    participant Pg as Attempt page
    participant At as AttemptService
    participant Hub as SignalR hub
    actor Iv as Invigilator browser
    participant DB as SQL Server

    St->>Pg: Open exam
    Pg->>At: Start or resume the attempt
    At->>DB: Save the attempt and the student's own paper
    St->>Hub: JoinAttempt
    Hub-->>Iv: StudentStatusChanged (online)
    loop While answering
        St->>Pg: SaveAnswer (fetch, every change)
        Pg->>At: Save answer
        At->>DB: Store answer
    end
    St->>Pg: RecordIntegrityEvent (left the page, pasted, opened developer tools)
    Pg->>DB: Store the flag
    Pg-->>Hub: Send the flag
    Hub-->>Iv: IntegrityFlag
    Iv->>Hub: WarnStudent or ExtendStudentTime
    Hub-->>St: InvigilatorWarning or new end time
    St->>Pg: Submit
    Pg->>At: Submit final answers
    At->>DB: Attempt submitted, objective marks saved
```

* **The server owns the clock.** Each student's end time is the session end plus their extra time. The browser only shows a countdown. If time runs out, the expired attempt worker submits the saved answers within 15 seconds, even if the browser is closed.
* **Answers are never lost on a bad connection.** Each answer is saved as it changes. After a lost connection the page reloads the saved answers and carries on.
* **The student never receives answer keys.** The paper sent to the browser has question text and options only. Marks are not shown at submission.
* **Flags are signals, not verdicts.** The browser reports them, the server stores them, and the invigilator and exam office judge them (see [Integrity reports](user-manual.md#integrity-reports-flags-incidents-and-decisions)).

### 3. Marking and results

* Objective questions (choice, true or false, numeric, short answer) are marked by `ObjectiveGrader` the moment the attempt is submitted. The rules are in [questions-and-grading.md](questions-and-grading.md).
* The lecturer marks essays against the rubric, then records each student's total. Only a staff member can put a mark into the record, so every mark has a person behind it.
* `ResultService` adds the mark to the **results record**. Entries are never edited or deleted. Each entry stores a SHA 256 hash of its own content and the hash of the entry before it, so changing any old mark directly in the database breaks the chain. The exam officer's **Record check** page walks the chain and shows where it breaks.
* The exam officer publishes the results. Students then see them, and an email is queued in the outbox.
* An upheld appeal adds a **new** entry with the corrected mark and the reason. The old mark stays in the record.

### 4. Transcripts

* A student creates a transcript. It is a snapshot of their published marks with a verification code, rendered as a PDF with a QR code.
* Anyone can open `/Verify`, or scan the QR code, to see whether the code is genuine and what it covers. This page needs no sign in and is rate limited.

## Who can see what

Access is checked twice: the page requires a role, and the service checks the signed in person again, for example that a lecturer teaches this course or that a student is enrolled. A user ID from the browser is never trusted; services read it from `ICurrentUser`.

| Data | Who reads it |
| --- | --- |
| Question bank and answer keys | Lecturers of the course and moderators |
| A student's answers | That student during the exam, lecturers of the course when marking |
| Flags, incident reports and conduct decisions | The session's invigilators, the exam office and administrators |
| Unpublished marks | Lecturers of the course and the exam office |
| Published marks | The student, lecturers of the course and the exam office |
| Audit log | The exam office and administrators |

## Where each table group lives

The database has 44 tables. They belong to features the same way the code does:

| Feature | Main tables |
| --- | --- |
| Users | `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles` and the other `AspNet` tables |
| Academic | `Faculties`, `Departments`, `Courses`, `CourseLecturer`, `Enrollment` |
| Scheduling | `ExamSessions`, `SessionInvigilator`, `Rooms`, `Accommodations` |
| Question bank | `Questions`, `QuestionOption`, `QuestionAcceptedAnswer`, `QuestionRubricCriterion` |
| Exams | `Exams`, `ExamSection`, `ExamSectionQuestion`, `ExamSelectionRule`, `ExamIntegrityPolicies`, `ExamPapers` |
| Attempts and integrity | `Attempts`, `AttemptAnswers`, `IntegrityEvents`, `IncidentReports`, `AttendanceRecords`, `IntegrityCases`, `IntegrityDefaults` |
| Grading and results | `GradingSubmissions`, `QuestionGrade`, `ResultEntries`, `ResultPublications`, `Appeals`, `Transcripts`, `TranscriptLine` |
| Platform | `AuditEntries`, `EmailMessages` (the email outbox), `PortalSettings`, `__EFMigrationsHistory` |

To look at them, connect SSMS to the database as described in the [README](../../.github/README.md#2-start-the-database). Only read data there. Changing marks by hand breaks the results chain, and the change will show up in **Record check**.
