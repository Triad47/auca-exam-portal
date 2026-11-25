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
Each exam has its own **integrity policy** with **Low**, **Medium** and **High** presets. Every feature can be switched on or off:

| Feature | What it does |
| --- | --- |
| Randomization | Shuffles questions and options |
| Copy, paste and selection blocking | Disables copying, pasting and selecting text |
| Tab switch tracking | Logs every time the student leaves the exam, with an optional limit |
| Fullscreen enforcement | Requires fullscreen and logs exits |
| Watermarking | Shows the student ID faintly across the screen |
| IP restriction | Allows exams only from campus networks or approved labs |

The policy locks once the exam starts and every change is recorded in the audit log. Integrity signals are flagged for **human review**. The system never punishes a student automatically.

### Taking an Exam
* Server controlled timer, autosave every few seconds, recovery after a lost connection
* Single active session per student, flag for review
* Submission receipt with a reference code

### Live Monitoring
* Invigilator dashboard powered by SignalR showing each student's status and live flags
* Warn, extend time, force submit and broadcast announcements

### Grading and Results
* Instant grading of objective questions
* Manual essay grading against a rubric
* Append only results chained by hash, with a record check page that finds any mark changed or deleted outside the portal
* Results published by the exam officer only when every student has a mark
* Student appeals, decided by the exam officer, with corrected marks added to the chain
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
| Administrator | Users, roles, academic structure, integrity presets, settings, audit log |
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

### Prerequisites

* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
* [Docker Desktop](https://www.docker.com/products/docker-desktop/) for PostgreSQL, or a local PostgreSQL 16 install
* Visual Studio 2022, VS Code or JetBrains Rider
* Git

### 1. Clone the repository

```bash
git clone https://github.com/Triad47/auca-exam-portal.git
cd auca-exam-portal
```

### 2. Start PostgreSQL

```bash
docker compose up -d
```

### 3. Install the EF Core tools

```bash
dotnet tool restore
```

### 4. Apply database migrations

```bash
dotnet ef database update --project src/AucaExamPortal.Infrastructure --startup-project src/AucaExamPortal.Web
```

### 5. Run the app

```bash
dotnet run --project src/AucaExamPortal.Web
```

Open **https://localhost:5001** in your browser. In Development the database is seeded on startup with roles, the [default accounts](#default-accounts), a small academic structure, three exam sessions and some results, so every page has something to show.

## Configuration

Settings live in `src/AucaExamPortal.Web/appsettings.json`. The development connection string matches `docker-compose.yml`, so nothing else is needed to get started. Keep real secrets out of Git by using **User Secrets**:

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

The database is seeded with these accounts in **Development** only.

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
* [ ] Integrity policies
* [ ] Exam room: server timer, autosave, submission
* [ ] Integrity scripts and live invigilator dashboard
* [x] Auto grading and manual essay grading
* [ ] User manual

How the remaining features plug into what exists is described in [docs/integration.md](docs/integration.md).

For the lecturer and moderator workflow, grading rules and implementation notes, see [Questions and grading](docs/questions-and-grading.md). The exam room connection still needs Person 3's review of the proposed service contract.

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
