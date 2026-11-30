# AUCA Exam Portal

A secure online examination, grading and results platform for the **Adventist University of Central Africa (AUCA)**, built with **ASP.NET Core Web App (Razor Pages)** on .NET 8.

Lecturers build exams from a shared question bank, students sit them online under monitored conditions, objective answers are graded automatically, and results are published with a tamper evident hash chain that anyone can verify.

This is a class project. The scope is split into a **core** we commit to delivering and **stretch goals** we add only if time allows.

## Table of Contents

* [Features](#features)
* [Tech Stack](#tech-stack)
* [Architecture](#architecture)
* [User Roles](#user-roles)
* [Project Structure](#project-structure)
* [Getting Started](#getting-started)
* [Configuration](#configuration)
* [Default Accounts](#default-accounts)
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
* Server controlled timer, autosave every few seconds, recovery after a lost connection
* Single active session per student, flag for review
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
* Student appeals, decided by the exam officer, with corrected marks added to the chain
* Integrity reports per exam: every flag, review note, incident report and attendance mark per student, with the exam office's recorded decision (no action, warning, or referral). Decisions never change marks
* PDF transcripts with a QR code and a public page that says whether a transcript is genuine, out of date or tampered with
* Email notifications sent in the background from an outbox

## Tech Stack

| Layer | Technology |
| --- | --- |
| Web | ASP.NET Core 8 Razor Pages, Bootstrap 5, vanilla JavaScript |
| Data | PostgreSQL 16, Entity Framework Core 8 |
| Auth | ASP.NET Core Identity (cookie authentication and roles) |
| Realtime | SignalR |
| Background work | .NET hosted services (`BackgroundService`) for the email outbox |
| PDF and QR | QuestPDF, QRCoder |
| Logging | Serilog |
| Testing | xUnit, SQLite in memory |
| Deployment | Docker, behind a reverse proxy |

## Architecture

The app is a **modular monolith** built on **Clean Architecture**: one application and one deployment, split into four projects with dependencies pointing inward.

```
Web  ──►  Application  ──►  Domain
 │              ▲
 └──►  Infrastructure
```

Inside each project, code is grouped by feature (`Academic`, `QuestionBank`, `Exams`, `Attempts`, `Integrity`, `Grading`, `Results`), and each feature has one owner. A feature talks to another feature only through its public service. The full rules are in [CONTRIBUTING.md](CONTRIBUTING.md#3-architecture-rules).

## User Roles

| Role | Main pages |
| --- | --- |
| Administrator | Users (search, edit, role changes, password resets, deactivation), courses, academic structure, portal settings (logo, institution name, academic term, integrity defaults, appeal deadline, result emails, password length, announcement banner), audit log. Also works as every staff role |
| Exam Officer | Exam sessions, rooms, extra time, results publishing, appeals, results record check |
| Lecturer | Question bank, exam builder, grading queue, results, appeals |
| Moderator | Question approval |
| Invigilator | Live monitor, incident reports, attendance |
| Student | My exams, exam room, my results, appeals, transcripts |
| External Verifier | Public transcript verification page (no login) |

## Project Structure

```
auca-exam-portal/
├── src/
│   ├── AucaExamPortal.Web/              # Razor Pages, SignalR hubs, endpoints
│   │   ├── Pages/
│   │   │   ├── Account/                 # Login, logout, access denied
│   │   │   ├── Admin/
│   │   │   ├── ExamOfficer/
│   │   │   ├── Lecturer/
│   │   │   ├── Moderator/
│   │   │   ├── Invigilator/
│   │   │   ├── Student/
│   │   │   └── Verify/                  # Public transcript verification
│   │   └── wwwroot/
│   │       ├── css/                     # tokens.css and site.css
│   │       └── js/
│   ├── AucaExamPortal.Application/      # Services, DTOs, interfaces, by feature
│   ├── AucaExamPortal.Domain/           # Entities and rules, by feature
│   └── AucaExamPortal.Infrastructure/   # DbContext, migrations, Identity, seeding
├── tests/
│   └── AucaExamPortal.UnitTests/
├── docs/                                # Decisions, deployment, how features connect
├── Dockerfile                           # Production container
├── Directory.Build.props                # Shared build settings (warnings are errors)
├── Directory.Packages.props             # Every package version in one place
├── docker-compose.yml                   # PostgreSQL for local development
├── CONTRIBUTING.md                      # Team rules. Read before writing code
└── README.md
```

## Getting Started

These steps run the portal on your own computer. They are written for Windows and PowerShell, and the same commands work on macOS and Linux.

### What you need

* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). Visual Studio 2022 with the "ASP.NET and web development" workload already includes it.
* [Git](https://git-scm.com/downloads)
* PostgreSQL 16 or newer, in one of two ways (pick one):
  * **Option A, Docker:** install [Docker Desktop](https://www.docker.com/products/docker-desktop/). The project starts the database for you.
  * **Option B, no Docker:** install [PostgreSQL for Windows](https://www.postgresql.org/download/windows/) (16 or newer). During setup, set the `postgres` user's password to `postgres` and keep port `5432`. Untick Stack Builder at the end.
* An editor: Visual Studio 2022, VS Code or JetBrains Rider.

Check .NET is installed with `dotnet --version`. It should print 8.0 or higher.

### 1. Get the code

```powershell
cd $HOME\Desktop
git clone https://github.com/Triad47/auca-exam-portal.git
cd auca-exam-portal
```

### 2. Start the database

* **Option A, Docker:** open Docker Desktop, wait until it says it is running, then run:

  ```powershell
  docker compose up -d
  ```

* **Option B, no Docker:** PostgreSQL already runs as a Windows service after installing. There is nothing to do.

You do not create the database yourself. The app creates `auca_exam_portal` and its tables the first time it starts.

### 3. Trust the local HTTPS certificate (once per computer)

```powershell
dotnet dev-certs https --trust
```

Choose **Yes** when Windows asks.

### 4. Run the app

```powershell
dotnet run --project src/AucaExamPortal.Web
```

Or open `AucaExamPortal.sln` in Visual Studio and press **F5**.

**In VS Code:**

1. Open the `auca-exam-portal` folder (**File**, then **Open Folder**).
2. Install the recommended extensions when VS Code offers them (**C# Dev Kit** and **C#**). If it does not ask, open the Extensions view and search `@recommended`.
3. Press **F5** (or **Run**, then **Start Debugging**) and choose **AUCA Exam Portal** if asked. VS Code builds the solution, starts the portal and opens https://localhost:5001 in your browser. Breakpoints work.
4. Press **Shift+F5** to stop.

Other tasks are under **Terminal**, then **Run Task**: **test** runs every test, and **watch** runs the portal and reloads it as you edit files.

Open **https://localhost:5001** and sign in with one of the [default accounts](#default-accounts). In Development the database is filled on first start with demo accounts for every role, three courses, past and upcoming exams, essays to grade, published results and appeals, so every page has something to show. A **Practice test** is open straight away: sign in as a student and select **Open exam**. The full list of accounts is in [Accounts and sign-in](docs/accounts.md), and how to use each role is in the [user manual](docs/user-manual.md).

### Trying a full exam

The demo data usually has a **Practice test** open (see [Accounts and sign-in](docs/accounts.md#what-the-demo-data-contains)). To build and sit your own exam from scratch:

1. Sign in as the **exam officer**, schedule a session for SENG 2111 a few minutes from now, and tick the invigilator.
2. Sign in as the **lecturer**, add questions to SENG 2111 and submit them.
3. Sign in as the **moderator** and approve them.
4. Sign in as the **lecturer**, create an exam for the new session, add a section and the questions, and publish it.
5. When the session starts, sign in as the **student**, select **Open exam**, read the briefing and select **Start exam**. Sign in as the **invigilator** in another browser and open **Monitor session** to watch live.

### If something goes wrong

| Problem | Fix |
| --- | --- |
| `Failed to connect to 127.0.0.1:5432` | The database is not running. Start Docker Desktop and run `docker compose up -d`, or start the `postgresql-x64-16` service in Windows Services. |
| `password authentication failed for user "postgres"` | Your PostgreSQL password is not `postgres`. Set yours without editing any file: `cd src/AucaExamPortal.Web` then `dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=auca_exam_portal;Username=postgres;Password=YOUR_PASSWORD"` |
| Port 5432 is already in use when starting Docker | PostgreSQL is already installed on your computer. Use Option B and skip Docker. |
| Errors about missing tables or columns after pulling new code | Your database is older than the code. Start clean: with Docker run `docker compose down -v` then `docker compose up -d`. Without Docker, delete the `auca_exam_portal` database in pgAdmin. Then run the app again. |
| `Filename too long` when cloning | Windows limits path length. Run `git config --global core.longpaths true`, or clone into a short folder such as `C:\dev`. |
| `Failed to bind to address https://127.0.0.1:5001` or port 5000 already in use | Another program uses that port. Pick free ports: `dotnet run --project src/AucaExamPortal.Web --urls "https://localhost:5101;http://localhost:5100"` and open https://localhost:5101. |
| The font looks different with no internet | The interface font loads from Google Fonts. Offline, the portal uses the system font and works normally. |
| The browser warns the connection is not private | Run `dotnet dev-certs https --trust` and restart the browser. |
| Visual Studio does not start the website | Right click `AucaExamPortal.Web` in Solution Explorer and choose **Set as Startup Project**. |

## Configuration

Settings live in `src/AucaExamPortal.Web/appsettings.json`. The development connection string matches both `docker-compose.yml` and a local PostgreSQL install with the password `postgres`, so nothing else is needed to get started. Keep real secrets out of Git by using **User Secrets**:

```bash
cd src/AucaExamPortal.Web
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=auca_exam_portal;Username=postgres;Password=postgres"
```

| Key | Purpose |
| --- | --- |
| `ConnectionStrings:Default` | PostgreSQL connection |
| `Email:*` | SMTP settings. Leave `Email:Host` empty to write emails to the log |
| `Bootstrap:*` | First administrator account outside Development |

To deploy, see [docs/deployment.md](docs/deployment.md).

## Default Accounts

The database is seeded with these accounts in **Development** only. The full list, including 24 more students, what the demo data contains and how real accounts are created, is in [Accounts and sign-in](docs/accounts.md). How to use each role is in the [user manual](docs/user-manual.md).

| Role | Email | Password |
| --- | --- | --- |
| Administrator | admin@auca.ac.rw | Admin@123 |
| Exam Officer | officer@auca.ac.rw | Officer@123 |
| Lecturer | lecturer@auca.ac.rw | Lecturer@123 |
| Moderator | moderator@auca.ac.rw | Moderator@123 |
| Invigilator | invigilator@auca.ac.rw | Invig@123 |
| Student | student@auca.ac.rw | Student@123 |

## Running Tests

```bash
dotnet test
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
* [x] [User manual](docs/user-manual.md) and [accounts guide](docs/accounts.md)

How the remaining features plug into what exists is described in [docs/integration.md](docs/integration.md).

For the lecturer and moderator workflow, grading rules and implementation notes, see [Questions and grading](docs/questions-and-grading.md).

### Stretch goals
* Calculated questions with randomized values, and code questions run in an isolated sandbox
* AI suggested essay scores, approved by the lecturer
* Webcam snapshots and face verification, keystroke analysis, multiple monitor detection
* Answer similarity analysis and item analysis
* Editing and cancelling scheduled sessions
* Two factor sign in for staff, SMS notifications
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
