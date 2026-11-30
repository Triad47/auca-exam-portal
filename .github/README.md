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

### Question Bank
* Question types: multiple choice, multiple response, true or false, fill in the blank, numeric (with tolerance), short answer and essay
* Tagging by course, topic, difficulty and marks
* Moderator approval before a question can be used
* Import many questions at once from a spreadsheet (CSV), with a downloadable template and a row by row check before anything is saved

### Exams
* Exam builder with sections, duration and random selection rules
* A unique paper for every student (shuffled questions and options)

### Scheduling
* Exam sessions with room and invigilator allocation
* Clash detection for rooms, invigilators and students, counting each student's extra time
* Extra time per student, applied automatically to their end time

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

The administrator chooses the default level and the campus network range under Settings; they apply to every session the exam office has not configured itself. The settings lock once the session starts and every change is recorded in the audit log. Integrity signals are flagged for **human review** on the invigilator's live monitor, where each flag can be marked as reviewed with a note. The system never punishes a student automatically.

### Taking an Exam
* Server controlled timer: the deadline is kept by the server, so a browser clock or a reload gives no extra time
* Each answer saves as it changes (typing saves 0.8 seconds after the student stops). Without a connection the page keeps retrying, and answers typed meanwhile survive a reload: they are put back and saved, and the page returns to the question the student was on
* Single active session per student: opening the exam on a second device ends the first
* Submission receipt with a reference code

### Live Monitoring
* Invigilator dashboard powered by SignalR showing each student's status and live flags
* Warn, extend time, force submit and broadcast announcements
* Attendance sheet per session, preselected from who opened the exam, and incident reports written by the invigilator. The exam office reads both on the session page

### Grading and Results
* Instant grading of objective questions
* Manual essay grading against a rubric
* Append only results chained by hash, with a record check page that finds any mark changed or deleted outside the portal
* Results published by the exam officer once grading is finished. Students without a mark (absent, or still being graded) are listed with the reason and see their mark as soon as it is recorded
* Student appeals, decided by the exam officer, with corrected marks added to the chain (at most two appeals per student per exam)
* Integrity reports per exam: every flag, review note, incident report and attendance mark per student, with the exam office's recorded decision (no action, warning, or referral). Decisions never change marks
* PDF transcripts with a QR code and a public page that says whether a transcript is genuine, out of date or tampered with
* Email notifications sent in the background from an outbox

### Security and accountability
* **Two step sign in** with an authenticator app, required for administrators and the exam office outside Development, with one time recovery codes
* **Sealed audit log:** every change (with old and new values), sign in, failed sign in, sign out, password change, and every time staff open a student's record, answers or conduct report, with the network address. A background job seals each entry into a hash chain within seconds, and **Record check** finds any entry changed or deleted in the database. The exam office reads it, so administrators are reviewed by someone else
* **Passwords:** a password set by an administrator must be changed at the next sign in. Passwords containing "AUCA", the person's name or number, or a common word such as *Password@2026* are refused
* **Sign in limits:** 5 wrong passwords pause one account on one network for 10 minutes, 50 failures pause a network for 15 minutes (2,000 on the campus network, where every student shares an address), and 20 lock the account. Bursts of failures raise an alert in the log and the audit log. An unknown email takes as long to answer as a real one
* **Limits on scripts:** per person limits on answer saves, transcript downloads and search; caps on flags per attempt and total extra time; requests over 2 MB refused
* Strict Content Security Policy, anti forgery tokens on every form and API call, role checks on every page and again in every service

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
