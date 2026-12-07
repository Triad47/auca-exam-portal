# AUCA Exam Portal

A secure online examination, grading and results platform for the **Adventist University of Central Africa (AUCA)**, built on **ASP.NET Core 10** with SQL Server. The existing Razor Pages remain available while workflows move to a Web API and Next.js with TypeScript.

The first Next.js slice covers sign in and administrative course listing and creation. Read [the migration guide](../backend/docs/next-migration.md) for setup, implemented endpoints, verification and the remaining sequence. The exam room continues to use its existing implementation during this stage.

Lecturers build exams from a shared question bank, students sit them online under monitored conditions, objective answers are graded automatically, and results are published with a tamper evident hash chain that anyone can verify. Every staff action, sign in and look at a student's data is kept in a sealed audit log.

This is a class project. The scope is split into a **core** we commit to delivering and **stretch goals** we add only if time allows.

## Table of Contents

* [Features](#features)
* [Tech Stack](#tech-stack)
* [Architecture](#architecture)
* [User Roles](#user-roles)
* [Project Structure](#project-structure)
* [Getting Started](#getting-started)
* [Configuration](#configuration)
* [Database Script](#database-script)
* [Default Accounts](#default-accounts)
* [Demo Walkthrough](#demo-walkthrough)
* [Running Tests](#running-tests)
* [Contributing](#contributing)
* [Roadmap](#roadmap)
* [Team](#team)
* [License](#license)

## Features

What the portal does today, grouped by area. Step by step instructions for each role are in the [user manual](../backend/docs/user-manual.md).

### Everyday use, for every role

* **A home page for each role** with one **next step** box (the most important thing waiting, with a button to do it), a **Needs you** list of other tasks and a **Coming up** list of upcoming exams. For example, the exam office sees *Marks ready to publish*, *Session without an invigilator* and *Conduct waiting for a decision*; a lecturer sees *Essays to grade* and exams whose paper is not published yet; a student sees an exam that is open now.
* **Search** in the top bar finds what each role may open, and nothing else: the exam office finds students by name or number and exams by course code; administrators also find staff and courses; lecturers find their own courses and exams; students and invigilators find their own exams. A single match opens straight away.
* **Bulk actions:** lists you can act on have a tick box on every row and a bar above them. Select rows, or select every row shown (after a search, only the matching rows), then choose the action. Each item passes the same checks and gets its own audit entry as if done alone; items already in that state are skipped and named; failures are listed with their reasons; actions that are hard to undo ask once first.

  | Page | Bulk actions |
  | --- | --- |
  | Users (administrator) | Deactivate, reactivate |
  | Question bank (lecturer) | Submit drafts for review |
  | Questions to review (moderator) | Approve; return with one reason |
  | Exam builder (lecturer) | Add several approved questions; remove entries from a section |
  | Grading (lecturer) | Record the totals of papers ready to record |
  | Extra time (exam office) | Remove extra time |
  | Integrity report (exam office) | One decision and reason for every selected student |
  | Live monitor (invigilator) | Warn, extend time, force submit; mark flags reviewed with one note |
  | Attendance (invigilator) | Mark present, late or absent |

* **Announcement banner** set by the administrator, shown at the top of every page (never inside the exam room).
* **Account settings:** see your details, change your password, and turn on **two step sign in**.
* **Works on phones and tablets.** Tables turn into cards on a small screen and nothing scrolls sideways. Every page works with the keyboard and a screen reader: visible labels, focus rings, landmarks, and timers and save messages that are read aloud.

### Question bank (lecturers and moderators)

* **Seven question types:** multiple choice, multiple response, true or false, fill in the blank, numeric (with a tolerance), short answer (several accepted answers) and essay (marking guidance and a rubric whose criteria add up to the question's marks).
* Every question has a course, topic, difficulty (easy, medium, hard) and marks.
* **Moderation before use:** a lecturer submits a question; a moderator approves it or returns it with a comment saying what to change. **Nobody can approve a question they wrote.** Only approved questions can go into an exam, and editing an approved question sends it back to draft.
* **Import from a spreadsheet:** download a CSV template with one worked example of each type, fill one question per row and upload it. Every row is checked with the same rules as the form; one mistake imports nothing and the page lists each row to fix. Imported questions arrive as drafts, ready for bulk submit. Up to 500 questions per file; files from Excel in French (semicolons, decimal commas) work too.

### Exam papers (lecturers)

* **Exam builder** with sections. Fill a section with chosen approved questions, with **random selection rules** (for example *3 medium questions on Transactions, 2 marks each*), or both.
* **Publishing checks** that every question is approved and that every random pool has enough questions. A published paper is frozen: later edits to a question never change a paper students have seen. Before the session starts it can be moved back to draft, changed and published again.
* **A unique paper for every student:** questions drawn from the pools and the order of questions and options are shuffled per student, once, and kept on every reload.

### Scheduling, rooms and extra time (exam office)

* **Exam sessions** with course, name, start time (Kigali time), duration, room and at least one invigilator.
* **Clash detection:** the portal refuses a booking, and says why, when the room, an invigilator or an enrolled student is already busy, counting each student's extra time.
* **Rooms** with their number of seats.
* **Extra time per student** as a percentage with a reason. It applies to every exam the student sits and is already included in every end time they see. The students enrolled in the course are emailed when an exam is scheduled.

### Before the exam (students)

* **My exams** and the home page list upcoming exams with date, time, room and the student's own end time.
* **Briefing page** (**Read the rules**): how long the exam is, how many questions and marks, and that exam's integrity rules, readable before the start.

### Taking an exam (students)

* **Server controlled timer:** the deadline is kept by the server, so changing the computer's clock or reloading gives no extra time. When time runs out the saved answers are submitted automatically, even if the laptop was closed.
* **Answers save as the student works:** a choice at once, typing 0.8 seconds after the student stops. Without a connection the page keeps retrying, and answers typed while offline survive a reload: they are put back and saved, and the page returns to the question the student was on. Leaving the page with an answer still unsaved asks first.
* **Question list** with filled squares for answered questions; **Review and submit** lists unanswered questions before the final submit.
* **One device at a time:** opening the exam on a second device ends it on the first.
* **Messages from the invigilator** (warnings and announcements) appear in the bar at the top.
* **Submission receipt** with a reference code.

### Integrity (configurable per exam)

The exam officer sets each session's **integrity level** on the session page, under Integrity settings: **Low**, **Medium** or **High**.

| Feature | Low | Medium | High |
| --- | --- | --- | --- |
| Questions and options shuffled for each student | | Yes | Yes |
| Student number watermark across the screen | Yes | Yes | Yes |
| Copy, paste and right click blocked and flagged | | Yes | Yes |
| Developer tools (Inspect element) shortcuts blocked, and opening them flagged | | Yes | Yes |
| Tab switches recorded, with a limit | | 5 | 3 |
| Full screen required, exits flagged | | | Yes |
| Connections from outside an allowed network flagged | | Optional | Optional |

The administrator chooses the default level and the campus network range under Settings; they apply to every session the exam office has not configured itself. The settings lock once the session starts, so every student sits under the same rules, and every change is recorded in the audit log. Integrity signals are flagged for **human review**. The system never punishes a student automatically, and lecturers never see flags, so marking stays separate from conduct.

### Live monitoring (invigilators)

* **Live monitor** powered by SignalR: every enrolled student with their status (not started, in progress, submitted), time left and number of flags, updated as it happens.
* **Actions during the exam:** send an announcement to the whole room, send a private warning, extend one student's time with a reason (up to 120 minutes at a time and 240 in total), or force submit. Each works for one student or for several selected at once.
* **Recent integrity flags** appear live; each can be marked reviewed with a note, one at a time or together.
* **Attendance sheet** preselected from who opened the exam, checked against ID cards.
* **Incident reports** for misconduct, a technical problem, a health issue or a disruption, about one student or the whole room. They go to the exam office and cannot be edited once saved.
* Sessions that ended in the last 30 days stay listed, with their integrity report.

### Session timing rules

The portal follows the life of a session, so nothing happens at the wrong moment:

| Before the start | During | After everyone has finished |
| --- | --- | --- |
| The monitor is a **class list**; attendance and incident reports open one hour before | Students start and resume; invigilator actions and announcements work | The monitor shows the final record, with students who **did not sit** |
| The paper can be edited and republished; integrity settings can change | Integrity settings are locked; **nobody can start after the scheduled end**, even with extra time (students who started on time keep theirs) | **Results can be published** and **conduct decisions recorded** |
| Announcements are refused, as nobody would see them | A session with a student on extra time stays live until they finish | Attendance and incident reports close three days after the end |

### Grading (lecturers)

* **Automatic marking** of multiple choice, multiple response (partial credit), true or false, fill in the blank, numeric and short answer questions the moment a paper is submitted.
* **Essay grading queue:** **Grade next essay** opens the next ungraded answer beside its rubric, with student names hidden so every paper is read the same way. Scores per criterion, optional feedback, and **Save and grade next**.
* **Recording totals** adds them to the results record: all finished totals at once, selected papers, or one paper after review. A recorded total can only change through an appeal.
* **Results** and **Appeals** pages for each lecturer's own courses: marks, class average, grade spread, and the exam office's decisions.

### Results, appeals and transcripts

* **Publishing** by the exam office once the exam is over. Students without a mark are listed with the reason (absent, did not open the exam, still writing, waiting for grading, essays not graded, total not recorded) and see their mark as soon as it is recorded later.
* **Grades** follow the AUCA Academic Regulations: A from 80%, B from 70%, C from 60%, Pass from 50%, Fail below 50%.
* **Append only results chained by hash:** a corrected mark is a new entry with its reason; the old one stays. **Record check** finds any mark changed or deleted in the database.
* **Appeals:** a student explains which questions they think were marked wrongly; the exam office sees the reason beside the marked paper and rejects it or upholds it with a corrected mark. An optional deadline after publication, and at most two appeals per student per exam, one at a time.
* **PDF transcripts** with a QR code and a 12 character verification code. The public **Verify** page, open to anyone without an account, says whether a transcript is genuine, out of date or tampered with.
* **Emails** from a background outbox when an exam is scheduled, results are published and an appeal is decided (results and appeal emails can be turned off in Settings).

### Conduct (exam office)

* **Integrity reports** per exam: one card per student with every flag and its time, the invigilator's review notes, incident reports and attendance; students waiting for a decision first.
* **Decisions:** no action needed, warning given, or referred to the disciplinary committee, each with a written reason, changeable later and kept in the audit log. Decisions never change marks. **Print report** gives a paper copy for a disciplinary meeting.
* The **Conduct** column on results shows each student's flags or decision beside their mark.

### Records and oversight

* **Student record** (exam office and administrators): courses, extra time, and every exam with attendance, mark and whether it is published, flags, incident reports, the decision and any appeal.
* **Audit log** (exam office and administrators): every change with old and new values, every sign in, failed sign in and sign out, every time staff open a student's record, answers or conduct report, and attack warnings, each with the network address. Searchable by action, person, details or address.
* **Record check** verifies both the results chain and the audit log chain, and names the first entry that no longer matches.

### Administration (administrators)

* **Users:** add, search, edit, change between staff roles, reset passwords (a temporary password shown once, which the person must replace at their next sign in), deactivate and reactivate. Nobody can change their own role or deactivate themselves.
* **Academic structure:** faculties, departments and courses; assign lecturers to courses; enrol students by pasting a list of student numbers.
* **Settings:** university logo (checked by file content, up to 1 MB), institution name, academic year and semester, default integrity level and campus network, appeal deadline, result and appeal emails, minimum password length, announcement banner, and the grade scale for reference.

### Security and accountability

* **Two step sign in** with an authenticator app, required for administrators and the exam office outside Development, with one time recovery codes
* **Sealed audit log:** every change (with old and new values), sign in, failed sign in, sign out, password change, and every time staff open a student's record, answers or conduct report, with the network address. A background job seals each entry into a hash chain within seconds, and **Record check** finds any entry changed or deleted in the database. The exam office reads it, so administrators are reviewed by someone else
* **Passwords:** a password set by an administrator must be changed at the next sign in. Passwords containing "AUCA", the person's name or number, or a common word such as *Password@2026* are refused
* **Sign in limits:** 5 wrong passwords pause one account on one network for 10 minutes, 50 failures pause a network for 15 minutes (2,000 on the campus network, where every student shares an address), and 20 lock the account. Bursts of failures raise an alert in the log and the audit log. An unknown email takes as long to answer as a real one
* **Limits on scripts:** per person limits on answer saves, transcript downloads and search; caps on flags per attempt and total extra time; requests over 2 MB refused
* Strict Content Security Policy, anti forgery tokens on every form and API call, role checks on every page and again in every service

### New web frontend (in progress)

The interface is moving to **Next.js with TypeScript** one screen at a time. Sign in and the administrator's course list and course creation already run in Next.js, against the new Web API; every other page is still served by the backend's Razor Pages and passed through, so the whole portal works from the frontend's address. See the [migration guide](../backend/docs/next-migration.md).

## Tech Stack

| Layer | Technology |
| --- | --- |
| Web | ASP.NET Core 10 (Razor Pages during migration, and a Web API), Bootstrap 5 |
| Frontend | Next.js 16, React 19, TypeScript, Node.js 24 |
| Data | SQL Server (LocalDB in development), Entity Framework Core 10 |
| Auth | ASP.NET Core Identity (cookie authentication, roles, authenticator app codes) |
| Realtime | SignalR |
| Background work | .NET hosted services (`BackgroundService`): submitting exams when time is up, sending emails, sealing the audit log |
| PDF and QR | QuestPDF, QRCoder |
| Logging | Serilog |
| Testing | xUnit, SQLite in memory, API tests through the real ASP.NET Core pipeline |
| Deployment | Docker, behind a reverse proxy |

## Architecture

The backend is a **modular monolith** built on **Clean Architecture**, split into four projects with dependencies pointing inward. The Next.js frontend runs as a separate process and communicates with the API.

```
Web  ──►  Application  ──►  Domain
 │              ▲
 └──►  Infrastructure
```

Inside each project, code is grouped by feature (`Academic`, `QuestionBank`, `Exams`, `Attempts`, `Integrity`, `Grading`, `Results`), and each feature has one owner. A feature talks to another feature only through its public service. The full rules are in [CONTRIBUTING.md](CONTRIBUTING.md#3-architecture-rules).

**[Architecture and data flow](../backend/docs/architecture.md)** shows the server, what happens when someone selects a button, the live exam room, and the path of an exam from question to transcript, with diagrams.

## User Roles

| Role | Main pages |
| --- | --- |
| Administrator | Users (search, edit, role changes, password resets, deactivation), courses, academic structure, portal settings (logo, institution name, academic term, integrity defaults, appeal deadline, result emails, password length, announcement banner), audit log. Also works as every staff role |
| Exam Officer | Exam sessions, rooms, extra time, results publishing, appeals, integrity reports, record check, audit log |
| Lecturer | Question bank, exam builder, grading queue, results, appeals |
| Moderator | Question approval |
| Invigilator | Live monitor, incident reports, attendance |
| Student | My exams, exam room, my results, appeals, transcripts |
| External Verifier | Public transcript verification page (no login) |

## Project Structure

```text
auca-exam-portal/
  backend/                             Everything .NET, plus docs and the database script
    src/
      AucaExamPortal.Web/              API, Identity endpoints, SignalR and retained Razor screens
      AucaExamPortal.Application/      Services, DTOs and application interfaces
      AucaExamPortal.Domain/           Entities and examination rules
      AucaExamPortal.Infrastructure/   Database, migrations, Identity and integrations
    tests/
      AucaExamPortal.UnitTests/
      AucaExamPortal.ApiTests/
      security/                        HTTP, load and SignalR assessment scripts
    docs/                              System and deployment documentation
    database/                          SQL script with the whole database and demo data
    AucaExamPortal.sln                 Backend solution
    Directory.Build.props              Shared .NET build settings
    Directory.Packages.props           Central .NET package versions
    Dockerfile                         Backend image
    docker-compose.yml                 Local SQL Server
  frontend/                            Next.js and TypeScript
    app/                               Pages and layouts
    components/                        React components
    lib/                               Browser API client and contracts
    public/                            Frontend public assets
  .github/                             This README, CONTRIBUTING.md and CI
  .vscode/                             F5 for the backend, the frontend or both, and build tasks
```

Read [backend setup](../backend/README.md) and [frontend setup](../frontend/README.md) to run each process. The solution and shared build settings live in `backend`. The frontend never connects directly to SQL Server. Existing Razor screens remain in the backend host until their replacements are ready.

## Getting Started

These steps run the portal on your own computer. They are written for Windows and PowerShell, and the same commands work on macOS and Linux.

### What you need

* [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Use an editor or Visual Studio version that supports this SDK.
* [Node.js 24](https://nodejs.org/) for the Next.js frontend.
* [Git](https://git-scm.com/downloads)
* SQL Server, in one of three ways (pick one):
  * **Option A, LocalDB (recommended):** it comes with Visual Studio 2022 (the "ASP.NET and web development" workload). Without Visual Studio, run the [SQL Server Express installer](https://www.microsoft.com/sql-server/sql-server-downloads), choose **Download Media**, then **LocalDB**, and run the downloaded `SqlLocalDB.msi`. Nothing to configure: the portal connects to `(localdb)\MSSQLLocalDB` by default.
  * **Option B, SQL Server Express or Developer:** install it from the same page and keep the default instance name `SQLEXPRESS`.
  * **Option C, Docker:** install [Docker Desktop](https://www.docker.com/products/docker-desktop/). The project starts SQL Server for you. Use this on macOS and Linux.
* [SQL Server Management Studio (SSMS)](https://learn.microsoft.com/sql/ssms/download-sql-server-management-studio-ssms) to look inside the database (optional).
* An editor: Visual Studio 2022, VS Code or JetBrains Rider.

Check both are installed with `dotnet --version` (it should print 10.0) and `node --version` (it should print v24).

### 1. Get the code

```powershell
cd $HOME\Desktop
git clone https://github.com/Triad47/auca-exam-portal.git
cd auca-exam-portal\backend
```

Run every `dotnet` and `docker compose` command below from this `backend` folder.

### 2. Start the database

* **Option A, LocalDB:** nothing to do. LocalDB starts by itself when the portal connects.
* **Option B, SQL Server Express:** tell the portal where it is, once, from the project folder:

  ```powershell
  dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost\SQLEXPRESS;Database=auca_exam_portal;Trusted_Connection=True;TrustServerCertificate=True" --project src/AucaExamPortal.Web
  ```

* **Option C, Docker:** open Docker Desktop, wait until it says it is running, then run these once:

  ```powershell
  docker compose up -d
  dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=auca_exam_portal;User Id=sa;Password=AucaDev@2026;TrustServerCertificate=True" --project src/AucaExamPortal.Web
  ```

You do not create the database yourself. The app creates `auca_exam_portal` and its tables the first time it starts.

**Looking inside with SSMS:** connect to `(localdb)\MSSQLLocalDB` with Windows Authentication (Option A), `localhost\SQLEXPRESS` (Option B), or `localhost,1433` with SQL Server Authentication, user `sa`, password `AucaDev@2026` (Option C). Tick **Trust server certificate** if SSMS asks. Then open **Databases**, **auca_exam_portal**, **Tables**.

### 3. Trust the local HTTPS certificate (once per computer)

```powershell
dotnet dev-certs https --trust
```

Choose **Yes** when Windows asks.

### 4. Run the app

```powershell
dotnet run --project src/AucaExamPortal.Web
```

Or open `backend/AucaExamPortal.sln` in Visual Studio and press **F5**.

**In VS Code:**

1. Open the `auca-exam-portal` folder (**File**, then **Open Folder**).
2. Install the recommended extensions when VS Code offers them (**C# Dev Kit** and **C#**). If it does not ask, open the Extensions view and search `@recommended`.
3. In **Run and Debug**, choose what to start, then press **F5**:
   * **Backend and frontend:** both, and the browser opens the Next.js sign in page at http://127.0.0.1:3000. Use this one normally. Run `npm ci` in the `frontend` folder once before the first time.
   * **AUCA Exam Portal:** the backend only, at https://localhost:5001. Breakpoints work.
   * **Frontend (Next.js):** the frontend only, when the backend is already running.

   VS Code remembers your choice, so the next F5 starts the same thing.
4. Press **Shift+F5** to stop. With **Backend and frontend** this stops both.

Other tasks are under **Terminal**, then **Run Task**: **test** runs every test, and **watch** runs the portal and reloads it as you edit files.

Open **https://localhost:5001** and sign in with one of the [default accounts](#default-accounts). In Development the database is filled on first start with demo accounts for every role, three courses, past and upcoming exams, essays to grade, published results and appeals, so every page has something to show. A **Practice test** is open straight away: sign in as a student and select **Open exam**. The full list of accounts is in [Accounts and sign-in](../backend/docs/accounts.md), and how to use each role is in the [user manual](../backend/docs/user-manual.md).

### 5. Run the frontend (Next.js)

With the backend running from step 4, open a second terminal:

```powershell
cd ..\frontend
npm ci
npm run dev
```

Open **http://127.0.0.1:3000** and sign in. The new Next.js screens (sign in, courses) appear there, and every other page is passed through from the backend, so the whole portal works from this one address. `npm run dev` expects the backend on `http://127.0.0.1:5002`; set `$env:PORTAL_API_ORIGIN` first if yours runs elsewhere. See the [frontend README](../frontend/README.md) for production builds.

### Trying a full exam

The demo data usually has a **Practice test** open (see [Accounts and sign-in](../backend/docs/accounts.md#what-the-demo-data-contains)). To build and sit your own exam from scratch:

1. Sign in as the **exam officer**, schedule a session for SENG 2111 a few minutes from now, and tick the invigilator.
2. Sign in as the **lecturer**, add questions to SENG 2111 and submit them.
3. Sign in as the **moderator** and approve them.
4. Sign in as the **lecturer**, create an exam for the new session, add a section and the questions, and publish it.
5. When the session starts, sign in as the **student**, select **Open exam**, read the briefing and select **Start exam**. Sign in as the **invigilator** in another browser and open **Monitor session** to watch live.

### If something goes wrong

| Problem | Fix |
| --- | --- |
| `A network-related or instance-specific error occurred` | The portal cannot reach SQL Server. Run `sqllocaldb info`: it should list `MSSQLLocalDB`. If the command is missing, install LocalDB (Option A), or use Option B or C and set the connection string as shown in step 2. With Docker, start Docker Desktop and run `docker compose up -d`. |
| `Login failed for user 'sa'` | The password in your connection string does not match `docker-compose.yml`. Set it again with the `dotnet user-secrets set` command in step 2. |
| Port 1433 is already in use when starting Docker | SQL Server is already installed on your computer. Use Option A or B and skip Docker. |
| Errors about missing tables or columns after pulling new code | Your database is older than the code. Start clean: delete `auca_exam_portal` in SSMS, or run `dotnet tool restore` then `dotnet ef database drop --force -p src/AucaExamPortal.Infrastructure -s src/AucaExamPortal.Web`. Then run the app again. |
| You had the portal running on PostgreSQL before | Nothing carries over. The portal creates a new SQL Server database with fresh demo data on its first start. |
| `Filename too long` when cloning | Windows limits path length. Run `git config --global core.longpaths true`, or clone into a short folder such as `C:\dev`. |
| The browser says *Your connection isn't private* on https://localhost:5001, or the portal stops with `Unable to configure HTTPS endpoint` | The local HTTPS certificate is missing or not trusted. Run `dotnet dev-certs https --trust` (step 3), choose **Yes**, then restart the portal and the browser. If it still fails, run `dotnet dev-certs https --clean` first. http://127.0.0.1:3000 works without it. |
| `Failed to bind to address` for port 5001 or 5002 | Another program uses that port, often another copy of the portal still running. Stop it, or pick free ports: `dotnet run --project src/AucaExamPortal.Web --urls "https://localhost:5101;http://localhost:5102"`, then start the frontend with `$env:PORTAL_API_ORIGIN = 'http://127.0.0.1:5102'`. |
| `Set PORTAL_API_ORIGIN to the backend address before building` | `npm run build` needs to know where the backend is: `$env:PORTAL_API_ORIGIN = 'http://127.0.0.1:5002'`, then build again. `npm run dev` does not need it. |
| Next.js pages load without styles or say the server could not be reached | The backend is not running, or not on port 5002. Start it first (step 4). |
| `frontend/next-env.d.ts` shows as changed in Git | Next.js rewrites it when `npm run dev` runs. Undo it with `git checkout frontend/next-env.d.ts`. |
| *Two step sign in* page after signing in as admin or exam officer | Only outside Development. Scan the code with an authenticator app, or run in Development, where it is off for the demo accounts. |
| The browser warns the connection is not private | Run `dotnet dev-certs https --trust` and restart the browser. |
| Visual Studio does not start the website | Right click `AucaExamPortal.Web` in Solution Explorer and choose **Set as Startup Project**. |

## Configuration

Settings live in `src/AucaExamPortal.Web/appsettings.json`. The development connection string points at LocalDB, so nothing else is needed to get started on Windows. To use another SQL Server, set the connection string with **User Secrets**, which keeps it out of Git:

```bash
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=auca_exam_portal;User Id=sa;Password=AucaDev@2026;TrustServerCertificate=True" --project src/AucaExamPortal.Web
```

To go back to LocalDB, run `dotnet user-secrets remove "ConnectionStrings:Default" --project src/AucaExamPortal.Web`.

| Key | Purpose |
| --- | --- |
| `ConnectionStrings:Default` | SQL Server connection |
| `Email:*` | SMTP settings. Leave `Email:Host` empty to write emails to the log |
| `Bootstrap:*` | First administrator account outside Development. It must choose a new password at its first sign in |
| `SignIn:RequireTwoFactorForStaff` | Two step sign in for administrators and the exam office. On by default, off in `appsettings.Development.json` for the demo |
| `ReverseProxy:*` | Proxies whose forwarded headers are trusted, and the public host names used in redirects and transcript links |
| `DataProtection:*` | Where sign in keys are stored so a restart does not sign everyone out |
| `RateLimits:PerPersonPerMinute` | Most requests one signed in person may make in a minute. Default 300. Answer saves, integrity flags and transcripts have their own tighter limits, and handing in an exam is never limited |
| `RateLimits:VisitorsPerAddressPerMinute` | Most requests from one network address before sign in. Default 1200, enough for about 400 students signing in at once from the campus's one address. Raise it for a larger campus |
| `PORTAL_API_ORIGIN` (frontend) | The backend address Next.js sends requests to. `npm run dev` defaults to `http://127.0.0.1:5002`; builds require it |

To deploy, see [docs/deployment.md](../backend/docs/deployment.md).

## Database Script

[database/auca_exam_portal.sql](../backend/database/auca_exam_portal.sql) builds the whole database in SQL Server in one go: all 44 tables and the full demo data (every account in [Default Accounts](#default-accounts), the courses, exams, answers, marks, appeals and transcripts). Use it to open the database in SSMS on your own laptop without running the portal first, or to load the demo data onto another SQL Server.

1. Open **SQL Server Management Studio** and connect to `(localdb)\MSSQLLocalDB` with Windows Authentication, ticking **Trust server certificate**. Any SQL Server you can sign in to works too.
2. Select **File**, **Open**, **File**, and choose `backend/database/auca_exam_portal.sql` from the project folder.
3. Select **Execute** (F5). It takes a few seconds and creates the `auca_exam_portal` database.
4. Refresh **Databases** in Object Explorer (F5), then open **auca_exam_portal**, **Tables**. Right click a table, for example `dbo.AspNetUsers`, and select **Select Top 1000 Rows**.
5. Run the portal as usual (step 4 of [Getting Started](#4-run-the-app)). It uses this database and you sign in with the demo accounts.

Good to know:

* **Running it twice is safe.** If `auca_exam_portal` already has data, the script adds nothing and prints a message. To load it again from scratch, delete the database in SSMS first (right click it, **Delete**, tick **Close existing connections**).
* **You do not need it to run the portal.** The portal creates the same database by itself on first start. The script is for looking at the data or setting up a database separately.
* **Exam times are fixed** at the moment the script was made, so the practice test in it has probably ended. When the portal starts and no practice test has run in the last day, it adds a new one that is open straight away. On the same day, schedule one as the exam officer instead.
* **Demo data only.** It holds the demo passwords from [Accounts and sign-in](../backend/docs/accounts.md). Never load it onto a real server.
* **Making a new copy** after the database changes: in SSMS, right click `auca_exam_portal`, select **Tasks**, **Generate Scripts**, choose all tables, then under **Advanced** set **Types of data to script** to **Schema and data**, and save over `backend/database/auca_exam_portal.sql`.

## Default Accounts

The database is seeded with these accounts in **Development** only. The full list, including 24 more students, what the demo data contains and how real accounts are created, is in [Accounts and sign-in](../backend/docs/accounts.md). How to use each role is in the [user manual](../backend/docs/user-manual.md).

| Role | Email | Password |
| --- | --- | --- |
| Administrator | admin@auca.ac.rw | Admin@123 |
| Exam Officer | officer@auca.ac.rw | Officer@123 |
| Lecturer | lecturer@auca.ac.rw | Lecturer@123 |
| Moderator | moderator@auca.ac.rw | Moderator@123 |
| Invigilator | invigilator@auca.ac.rw | Invig@123 |
| Student | student@auca.ac.rw | Student@123 |

## Demo Walkthrough

A live demo of about 15 minutes that follows one exam from question to transcript. Each act says who to sign in as, what to select, and what to tell the audience.

### Before you present

1. Start the portal with **Backend and frontend** (step 4 of [Getting Started](#4-run-the-app)) and open http://127.0.0.1:3000, or https://localhost:5001 for the backend alone. Both show the whole portal.
2. Open a **private window** next to it (Ctrl+Shift+N in Edge or Chrome). You need two windows to show the student and the invigilator at the same time.
3. Sign in as a student and check the home page says **Practice test is open now**, then sign out.
4. Zoom the browser to 125% (Ctrl and +) so the room can read it.

The practice test stays open for two hours after the portal creates it. If it has closed, stop the portal, run the command below, and start the portal again. It rebuilds the demo data with a new practice test, open straight away.

```powershell
dotnet ef database drop --force -p src/AucaExamPortal.Infrastructure -s src/AucaExamPortal.Web
```

### Opening (1 minute)

> The AUCA Exam Portal runs a university exam from start to finish: writing questions, checking them, scheduling, sitting the exam online, live supervision, marking, results, appeals and transcripts. Every step belongs to a different role, so no single person controls an exam. That is what keeps it fair. Administrators can open every staff page to cover for someone, and everything they do is in the audit log.

**Write questions** → **Approve** → **Schedule** → **Publish exam** → **Sit and supervise** → **Mark** → **Publish results** → **Appeal** → **Transcript**

### Act 1. The administrator sets things up (1.5 minutes)

Sign in as `admin@auca.ac.rw` / `Admin@123`.

1. Show the home page: what needs attention, for example **INSY 2312** has no lecturer yet.
2. Open **Users** and type a name in the search box.
3. Open **Audit log** (under Exam office): every change, sign in and look at a student's record shows who, when, from which network address and what changed. **Record check** proves none of it was edited.
4. Sign out.

> The administrator manages people, courses and settings and can cover any staff role. Everything they do, including signing in, is in a sealed audit log that the exam office also reads.

### Act 2. The lecturer writes, the moderator approves (2 minutes)

1. Sign in as `lecturer@auca.ac.rw` / `Lecturer@123`. Open a course's questions and show the question types (multiple choice, true or false, numeric, short answer, essay with a rubric) and their status. Sign out.
2. Sign in as `moderator@auca.ac.rw` / `Moderator@123`. Open **Questions to review**, open one, choose **Approve question** and select **Record decision**. Sign out.

> Only approved questions can go into an exam, and nobody can approve their own question. When an exam is published its questions are frozen, so later edits cannot change a paper students have already seen.

### Act 3. The student sits the exam, the invigilator watches live (4 minutes)

This is the centre of the demo. Put the two windows side by side.

* **Window 1 (student):** `s25130@auca.ac.rw` / `Student@123`
* **Window 2, private (invigilator):** `invigilator@auca.ac.rw` / `Invig@123`

1. Invigilator: open **Live sessions**, then **Monitor session** for the SENG 3215 Practice test.
2. Student: select **Open exam**, show the briefing, select **Start exam**. The student turns to *In progress* on the monitor straight away.
3. Student: answer two or three questions. Point at *Saved* in the top bar after each one.
4. Student: switch to another tab and back, or try to paste text. The flag appears on the monitor under *Recent integrity flags*.
5. Invigilator: select **Send warning** for that student. The message arrives in the student's top bar.
6. Student: refresh the page (F5). The answers are still there, and the page returns to the question they were on.
7. Student: select **Review and submit**, then **Submit exam**. Show the receipt and its reference code. The monitor shows *Submitted*.
8. Sign out of both windows.

> Answers save as the student types, so a power cut or lost connection loses nothing. The server keeps the time, not the browser: if time runs out, the saved answers are submitted even if the laptop is closed. Leaving the page, pasting or opening developer tools is recorded and sent to the invigilator live. These flags are signals for a person to judge. They never change a mark by themselves.

### Act 4. The lecturer marks (2 minutes)

Sign in as `lecturer@auca.ac.rw` / `Lecturer@123`.

1. Open **Grading**. Objective questions are already marked.
2. On **Quiz 2**, select **Grade next essay**, fill in the rubric scores and select **Save and grade next**.
3. Back on **Grading**, record the finished totals.
4. Sign out.

> The computer marks multiple choice, true or false, numeric and short answers the moment the student submits. Lecturers only mark essays, against a rubric. Every mark is entered by a named staff member.

### Act 5. The exam office judges conduct, publishes and decides appeals (3 minutes)

Sign in as `officer@auca.ac.rw` / `Officer@123`.

1. Open **Integrity reports**, then the Practice test. Find the student from act 3: their flags, the invigilator's note and attendance. Choose **Warning given**, write a reason and select **Save decision**.
2. Open a past session's **Results**. Show why some students have no mark yet, then select **Publish N results** if the button is there.
3. Open **Appeals**, open one, uphold it with a corrected mark and select **Send decision**.
4. Open **Record check**. It confirms the results record and the audit log are both intact.
5. Type a student's name, for example `Aline`, in the search box at the top.
6. Sign out.

> Marks are never edited or deleted. A corrected mark is a new entry with its reason, and the old one stays. Each entry is sealed with a fingerprint of the entry before it, so if anyone changed a mark directly in the database, Record check would show exactly where. The audit log is sealed the same way. Conduct decisions are separate from marks: lecturers never see flags.

### Act 6. The student gets results and a transcript anyone can check (1.5 minutes)

Sign in as `student@auca.ac.rw` / `Student@123`.

1. Open **My results**: mark, percentage and grade. Point at **Appeal this result**.
2. Open **Transcripts**, select **Create new transcript**, download the PDF and show the QR code and verification code.
3. In the private window, without signing in, open https://localhost:5001/Verify and enter the code. It shows *Genuine*.

> An employer or another university can check a transcript without an account, by scanning the QR code or typing the code. A forged transcript has no matching code.

### Closing (1 minute)

> It is one ASP.NET Core 10 backend with a SQL Server database. Razor Pages remain available during the Next.js and TypeScript migration. The live monitor uses SignalR. Three background workers submit exams when time is up, send emails and seal the audit log. The new Next.js and TypeScript frontend serves the migrated screens and passes the rest through to the backend. The backend has four layers, Web, Application, Domain and Infrastructure, with each feature owned by one team member. Tests cover business behaviour and the new HTTP boundary.

The diagrams are in [Architecture and data flow](../backend/docs/architecture.md).

### Questions you may get

| Question | Answer |
| --- | --- |
| Can a student cheat with a second device or a phone? | No website can see another device. The portal records what it can see in the browser, and the invigilator still watches the room. Flags go to a person, never straight to a penalty. |
| What if the internet drops during the exam? | Each answer is saved as it changes, and the page keeps retrying. Answers typed while offline survive a reload and are saved when the connection returns. If the computer itself fails, the student signs in elsewhere and continues; the server's clock decides the end time, and the invigilator can add time. |
| Can an administrator change a mark? | Yes, but never unseen. An administrator can also act as lecturer or exam officer to cover for someone, so they can grade or decide an appeal. Each change is in the audit log and added to the results chain, never overwriting the old mark. A change made directly in the database is caught by Record check. |
| Who decides if a student cheated? | The exam office, after reading the integrity report. A referral goes to the university's disciplinary committee outside the portal. |
| What about students with extra time? | The exam officer sets it per student. Their end time already includes it everywhere it is shown. |
| Who can see what staff did? | The exam office and administrators read the audit log: every change, sign in and look at a student's data, with the network address. Record check proves no entry was edited or deleted. |

### If something goes wrong on stage

| What you see | Do this |
| --- | --- |
| No **Open exam** button for the student | The practice test closed, or that student already submitted it. Sign in as another student, `s25131` to `s25140`, with the same password. |
| The flag does not appear on the monitor | Refresh the invigilator's window. Flags are also listed in the exam office's **Integrity reports**. |
| The browser warns the connection is not private | Select **Advanced**, then continue. It is the local development certificate. |
| The page does not load at all | The portal stopped. Start it again with F5 or `dotnet run`. It takes about ten seconds. |
| A student is locked out | Five wrong passwords for one account from one computer pause it there for 10 minutes. Use a different student account, or restart the portal, which clears the count. |
| *Too many failed sign ins from this network* | 50 wrong passwords from one computer or network within 15 minutes pause sign in from there. Wait, or restart the portal, which clears the count. |

## Running Tests

From the `backend` folder (unit tests and API tests):

```bash
dotnet test
```

From the `frontend` folder (type checks and a production build):

```bash
npm run typecheck
$env:PORTAL_API_ORIGIN = 'http://127.0.0.1:5002'
npm run build
```

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) before writing any code. It covers architecture, coding rules, design rules, Git workflow and the checklist every pull request is reviewed against.

## Roadmap

### Core
* [x] Project setup, Identity, roles and academic structure
* [x] User accounts, faculties, departments, lecturer assignment and enrolment
* [x] Scheduling with clash detection and extra time
* [x] Hash chained results, publishing, appeals, PDF transcripts with QR verification
* [x] Email notifications and deployment
* [x] Question bank and moderation
* [x] Exam builder and unique papers
* [x] Integrity policies
* [x] Exam room: server timer, autosave, submission
* [x] Integrity scripts and live invigilator dashboard
* [x] Auto grading and manual essay grading
* [x] [User manual](../backend/docs/user-manual.md) and [accounts guide](../backend/docs/accounts.md)
* [x] Two step sign in for staff, sealed audit log, sign in and abuse limits ([audit](../backend/docs/audit.md), [rate limits and abuse](../backend/docs/rate-limits-and-abuse.md))
* [ ] Next.js migration: sign in and courses done, other screens still served by Razor Pages ([migration guide](../backend/docs/next-migration.md))

How the remaining features plug into what exists is described in [docs/integration.md](../backend/docs/integration.md).

For the lecturer and moderator workflow, grading rules and implementation notes, see [Questions and grading](../backend/docs/questions-and-grading.md).

### Stretch goals
* Calculated questions with randomized values, and code questions run in an isolated sandbox
* AI suggested essay scores, approved by the lecturer
* Webcam snapshots and face verification, keystroke analysis, multiple monitor detection
* Answer similarity analysis and item analysis
* Editing and cancelling scheduled sessions
* SMS notifications
* French and Kinyarwanda interface, Moodle integration

## Team

| Name | Role | Area | GitHub |
| --- | --- | --- | --- |
| | Team lead | Platform and Results | |
| | Developer | Questions and Grading | |
| | Developer | Exam Room and Integrity | |

**Supervisor:**

## License

This project was developed as an academic project at the Adventist University of Central Africa. All rights reserved by the authors unless a license is added.
