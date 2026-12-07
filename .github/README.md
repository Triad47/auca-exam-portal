# AUCA Exam Portal

The AUCA Exam Portal helps the Adventist University of Central Africa run exams online. Lecturers prepare questions, moderators review them, and the exam office sets the schedule. Students sit the exam in a browser. Invigilators monitor the sitting, lecturers finish marking, and the exam office publishes the results. Students can appeal a mark or download a transcript that someone else can verify.

This is an academic project. The features below are implemented. The [roadmap](#roadmap) lists work still planned.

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

### Home, search and accounts

* **A home page for each role.** The page shows the next task, other items that need attention and upcoming exams. A student can open a live exam, a lecturer can find essays to mark, and an exam officer can find results ready to publish.
* **Search within your role.** The search box only returns records the signed in person may open. Students find their own exams. Lecturers find their own courses and exams. The exam office can find students and sessions. Administrators can also find staff and courses.
* **Account settings.** People can view their account details, change their password and set up an authenticator app. Recovery codes can be used once each. A password set by an administrator must be replaced at the next sign in.
* **Shared announcements and accessible controls.** Administrators can display a notice across the main portal. Invigilators send exam room announcements separately. The interface includes keyboard navigation, labels for screen readers, save status messages and layouts that adapt to smaller screens.

### Administration

* Create users, edit their details, change staff roles, reset passwords, and deactivate or reactivate accounts. A temporary password is shown once. Administrators cannot change their own role or deactivate their own account.
* Set up faculties, departments and courses. Assign lecturers and enrol students by pasting their student numbers.
* Set the institution name, logo, academic year and semester. Administrators also choose password rules, exam integrity defaults, the campus network, the appeal deadline, which result and appeal emails are sent, and the announcement banner. Settings show the grade scale used by the portal.

### Questions and papers

* **Question bank.** Lecturers write multiple choice, multiple response, true or false, fill in the blank, numeric, short answer and essay questions. Each question belongs to a course and has a topic, difficulty and mark value. Numeric questions can accept a range. Short answers can accept several spellings or answers. Essays can include marking guidance and a rubric with marks for each criterion.
* **CSV import.** Lecturers can download a template, fill in up to 500 questions and import them as drafts. The portal checks the whole file and points out which rows need correction. The importer also accepts semicolon separated CSV files with decimal commas.
* **Moderation.** A lecturer submits a draft for review. A moderator approves it or returns it with a reason. Authors cannot approve their own questions. Editing an approved question sends it back to draft.
* **Exam builder.** Lecturers organise a paper into sections. They can pick approved questions or set rules that draw questions from a pool, such as three medium questions on one topic. The portal checks that each pool has enough approved questions before publication.
* **Published papers.** Publication preserves the questions and marking rules for that exam. The lecturer can send the paper back to draft before the sitting begins. Pool rules can give students different questions. When shuffling is enabled, question and option order can vary too. Reloading keeps the same paper for that student.

### Scheduling and extra time

* **Exam sessions.** The exam office chooses the course, date, start time, duration, room and invigilators. Times appear in Kigali time. Rooms have seating limits. The portal checks for room, invigilator and student clashes, including time allowances.
* **Extra time.** The exam office can give a student extra time as a percentage and record the reason. The student sees their own deadline. During a sitting, an invigilator can also extend an individual attempt and record why.
* **Before the exam.** Students see their schedule and a briefing with the duration, questions, marks and rules. A student must start within the scheduled window. Time allowances extend an attempt that began on time.

### Taking an exam

* **Saved answers.** Choices save as students select them. Written answers save after a short typing pause. The page shows whether a save succeeded and retries when the connection drops. A draft in the same browser tab can be restored on reload.
* **Server timer.** The server decides when the exam starts and ends. Reloading the page leaves the deadline in place. At the deadline, the portal submits the answers it has already saved, even if the student closes the browser.
* **One active session.** Resuming renews the exam session and blocks saves from older pages. The exam credential stays in a protected cookie. Each page identifies which session opened it.
* **Review and receipt.** Students can jump between questions, see which ones have answers and review missing answers before handing in. The page waits for outstanding saves before a manual submission. After submission, it shows a receipt with a reference code.

### Exam rules, attendance and live monitoring

* **Exam settings.** Low adds a student number watermark. Medium adds shuffling, clipboard restrictions and tab visibility logging. High also tracks exits from full screen. Custom settings let the exam office choose the rules individually. A configured network range can flag a connection from outside that range. Settings lock when the session starts.
* **Live exam monitor.** Invigilators see who has started or submitted, how much time remains and which flags have arrived. They can send a room announcement or a private warning, add time with a reason, and force a submission when necessary.
* **Attendance and incident reports.** Invigilators mark students present, late or absent and can record a technical problem, health issue, disruption or suspected misconduct. They can review individual flags and add notes. Recent sessions remain available for follow up.
* **Human review.** The exam office sees attendance, flags and incidents together. It can record no action, a warning or a referral, with a written reason, and print the report. These decisions never change a grade. Lecturers mark papers without the conduct record.

### Marking, results and appeals

* **Automatic marking.** On submission, the portal marks multiple choice, multiple response, true or false, fill in the blank, numeric and short answer questions. Multiple response can earn partial credit.
* **Essay marking.** Lecturers open the next unmarked essay, see its rubric and enter marks for each criterion. They can add feedback. The marking queue hides the student name. Lecturers can review papers and record one total or several finished totals.
* **Publishing results.** The exam office releases marks after the sitting is over. Staff can see why a mark is still missing. When a remaining mark is recorded for an already published sitting, the student can see it. The portal uses A from 80%, B from 70%, C from 60%, Pass from 50% and Fail below 50%.
* **Appeals.** Students explain which part of a published mark they want checked. The exam office reviews the marked paper, explains the decision and records any correction. A correction adds a new result entry and keeps the earlier mark. Students can submit up to two appeals per exam, one at a time, within the deadline if one is set. Lecturers can see marks, class averages, grade spread and appeal outcomes for their courses.

### Transcripts and records

* **PDF transcripts.** Students can create, preview, open and download a transcript based on published marks. It includes a credit weighted average, a QR code and a 12 character verification code.
* **Public verification.** Anyone with the code can check the transcript without an account. The page says whether the transcript matches the official record, has been superseded by a corrected result, or cannot be trusted.
* **Student record.** The exam office can see a student's courses, extra time, attendance, marks, publication status and any conduct decisions or appeals.
* **Audit log and record check.** Authorized staff can search recorded changes, sign ins, failed sign ins and certain views of student records. A background task links audit entries with digital fingerprints. The record check verifies both the audit and result histories.

### Access, safeguards and notifications

* **Role and record checks.** The server checks who can open or change an exam, answer, result or transcript. Two step sign in is required for administrators and exam officers in the standard production configuration.
* **Request protections.** The portal limits repeated sign in attempts and high volume actions such as search, answer saves and transcript downloads. It checks that changes come from the person's session and limits request sizes.
* **Result integrity.** Each result stores a digital fingerprint tied to the preceding record. The portal also keeps the latest checkpoint outside the database. Deleting the last result or restoring an older database is detected when the latest checkpoint file is preserved. A mismatch stops new marks, result publication and new transcript issuance until the records are checked.
* **Email queue.** Scheduled exams, published results and appeal decisions can trigger email. Messages are queued so an email outage does not stop the portal. A working mail server is needed for delivery.

### Actions on several records at once

| Page | What you can do together |
| --- | --- |
| Users | Deactivate or reactivate selected accounts |
| Question bank and moderation | Submit drafts, approve questions or return them with a reason |
| Exam builder | Add approved questions or remove selected section entries |
| Grading | Record totals for papers that are ready |
| Extra time | Remove selected allowances |
| Live monitor | Warn students, extend time, submit attempts or review flags |
| Attendance and conduct | Mark attendance or record a conduct decision for selected students |

The portal checks each selected record and reports which actions succeeded, which were skipped and what needs attention.

### Current interface and verification

Next.js serves sign in, the administrator's course list and the add course form. Course details, the exam room and the remaining workflows still run on ASP.NET Core Razor Pages. The web API is available to the new screens, with documentation for administrators. [Frontend migration guide](../backend/docs/next-migration.md)

The local exam test covered 50 students, 20 questions per student, 1,000 saved answers and 50 submission receipts. It also ran grading, publication and transcript verification. The browser review covered sign in, the exam room, older tabs and the mobile navigation. Production capacity needs a separate test on the deployment environment. [Verification records](../backend/docs/audit.md#browser-inspection-7-december-2026)

For instructions by role, see the [user manual](../backend/docs/user-manual.md).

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
  $env:AUCA_DEV_SQL_PASSWORD = Read-Host "Choose a password for local SQL Server" -MaskInput
  docker compose up -d
  dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=auca_exam_portal;User Id=sa;Password=$env:AUCA_DEV_SQL_PASSWORD;TrustServerCertificate=True" --project src/AucaExamPortal.Web
  ```

You do not create the database yourself. The app creates `auca_exam_portal` and its tables the first time it starts.

**Looking inside with SSMS:** connect to `(localdb)\MSSQLLocalDB` with Windows Authentication (Option A), `localhost\SQLEXPRESS` (Option B), or `localhost,1433` with SQL Server Authentication, user `sa` and the password you set for Docker (Option C). Tick **Trust server certificate** if SSMS asks on this local setup. Then open **Databases**, **auca_exam_portal**, **Tables**.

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
| `Email:*` | Mail server settings. If `Email:Host` is empty, queued mail stays pending |
| `Bootstrap:*` | First administrator account outside Development. It must choose a new password at its first sign in |
| `SignIn:RequireTwoFactorForStaff` | Two step sign in for administrators and the exam office. On by default, off in `appsettings.Development.json` for the demo |
| `ReverseProxy:*` | Proxies whose forwarded headers are trusted, and the public host names used in redirects and transcript links |
| `DataProtection:*` | Where sign in keys are stored so a restart does not sign everyone out |
| `Results:CheckpointPath` | Where the separate result checkpoint file is stored. Keep it on storage that a database restore leaves intact |
| `RateLimits:PerPersonPerMinute` | Most requests one signed in person may make in a minute. Default 300. Answer saves, integrity flags and transcripts have their own tighter limits, and handing in an exam is never limited |
| `RateLimits:VisitorsPerAddressPerMinute` | Most requests from one network address before sign in. Default 1200, enough for about 400 students signing in at once from the campus's one address. Raise it for a larger campus |
| `PORTAL_API_ORIGIN` (frontend) | The backend address Next.js sends requests to. `npm run dev` defaults to `http://127.0.0.1:5002`; builds require it |

To deploy, see [docs/deployment.md](../backend/docs/deployment.md).

## Database Script

[database/auca_exam_portal.sql](../backend/database/auca_exam_portal.sql) builds the whole database in SQL Server in one go: all 45 tables and the full demo data (every account in [Default Accounts](#default-accounts), the courses, exams, answers, marks, appeals and transcripts). Use it to open the database in SSMS on your own laptop without running the portal first, or to load the demo data onto another SQL Server.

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

> Answers save as the student types. The exam room shows whether a save succeeded. When time runs out, the server submits the saved answers. Depending on exam settings, leaving the page or trying to paste sends a flag to the invigilator for review.

### Act 4. The lecturer marks (2 minutes)

Sign in as `lecturer@auca.ac.rw` / `Lecturer@123`.

1. Open **Grading**. Objective questions are already marked.
2. On **Quiz 2**, select **Grade next essay**, fill in the rubric scores and select **Save and grade next**.
3. Back on **Grading**, record the finished totals.
4. Sign out.

> The computer marks multiple choice, true or false, numeric and short answers the moment the student submits. Lecturers only mark essays, against a rubric. Every mark is entered by a named staff member.

### Act 5. The exam office judges conduct, publishes and decides appeals (3 minutes)

Sign in as `officer@auca.ac.rw` / `Officer@123`.

1. Open the Practice test under **Integrity reports** and review the live evidence. To show a conduct decision, open a finished sitting with a report, choose an outcome and enter a reason.
2. Open a past session's **Results**. Show why some students have no mark yet, then select **Publish N results** if the button is there.
3. Open **Appeals**, open one, uphold it with a corrected mark and select **Send decision**.
4. Open **Record check**. It confirms the results record and the audit log are both intact.
5. Type a student's name, for example `Aline`, in the search box at the top.
6. Sign out.

> A correction adds a new mark and keeps the earlier entry. Record check compares the marks with their linked fingerprints and the separate checkpoint file. The audit log has its own linked fingerprints. Lecturers mark papers without the conduct record.

### Act 6. The student gets results and a transcript anyone can check (1.5 minutes)

Sign in as `student@auca.ac.rw` / `Student@123`.

1. Open **My results**: mark, percentage and grade. Point at **Appeal this result**.
2. Open **Transcripts**, select **Create new transcript**, download the PDF and show the QR code and verification code.
3. In the private window, without signing in, open https://localhost:5001/Verify and enter the code. It shows *Genuine*.

> An employer or another university can scan the QR code or enter the code without an account. The page reports whether the portal's copy matches the current results.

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
| Who can see what staff did? | The exam office and administrators read the audit log. It records changes, sign ins and certain views of student records. Record check reports entries that fail its integrity checks. |

### If something goes wrong on stage

| What you see | Do this |
| --- | --- |
| No **Open exam** button for the student | The practice test closed, or that student already submitted it. Sign in as another student, `s25131` to `s25140`, with the same password. |
| The flag does not appear on the monitor | Refresh the invigilator's window. Flags are also listed in the exam office's **Integrity reports**. |
| The browser warns the connection is not private | Trust the local certificate using step 3 and restart the browser before presenting. |
| The page does not load at all | The portal stopped. Start it again with F5 or `dotnet run`. It takes about ten seconds. |
| A student is locked out | Five wrong passwords for one account from one computer pause it there for 10 minutes. Use a different student account, or restart the portal, which clears the count. |
| *Too many failed sign ins from this network* | 50 wrong passwords from one computer or network within 15 minutes pause sign in from there. Wait, or restart the portal, which clears the count. |

## Running Tests

From the `backend` folder (unit tests and API tests):

```bash
dotnet test
node --test tests/browser/exam-room.test.mjs
```

From the `frontend` folder (type checks and a production build):

```powershell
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
