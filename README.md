# AUCA Exam Portal

A secure online examination, grading and results platform for the **Adventist University of Central Africa (AUCA)**, built with **ASP.NET Core Web App (Razor Pages)** on .NET 8.

Lecturers build exams from a shared question bank, students sit them online under monitored conditions, answers are graded automatically where possible, and results are published with a tamper evident hash chain that anyone can verify.

## Table of Contents

* [Features](#features)
* [Tech Stack](#tech-stack)
* [User Roles](#user-roles)
* [Project Structure](#project-structure)
* [Getting Started](#getting-started)
* [Configuration](#configuration)
* [Default Accounts](#default-accounts)
* [Running Tests](#running-tests)
* [Git Workflow](#git-workflow)
* [Roadmap](#roadmap)
* [Team](#team)
* [License](#license)

## Features

### Question Bank
* Question types: multiple choice, multiple response, true or false, fill in the blank, numeric, calculated (randomized values), short answer, essay and code
* Tagging by course, topic, difficulty and marks
* Moderator approval before a question can be used
* Item analysis to flag questions that are too easy, too hard or misleading

### Exams
* Exam builder with sections, duration and random selection rules
* A unique paper for every student (shuffled questions, shuffled options, randomized numbers)
* Scheduling with clash detection, room and invigilator allocation
* Per student accommodations such as extra time

### Integrity (configurable per exam)
Each exam has its own **integrity policy** with **Low**, **Medium** and **High** presets. Every feature can be switched on or off:

| Feature | What it does |
| --- | --- |
| Randomization | Shuffles questions, options and numeric values |
| Copy paste and text selection blocking | Disables copying, pasting and selecting text |
| Tab switch tracking | Logs every time the student leaves the exam, with an optional limit and auto submit |
| Fullscreen enforcement | Requires fullscreen and logs exits |
| DevTools and multiple monitor detection | Flags developer tools and extra screens where the browser supports it |
| Webcam snapshots and face verification | Random snapshots compared with the student photo |
| Keystroke analysis | Compares typing rhythm to detect a different person typing |
| Watermarking | Shows the student ID faintly across the screen |
| IP restriction | Allows exams only from campus networks or approved labs |

The policy locks once the exam starts, and every change is recorded in the audit log. Integrity signals are flagged for **human review**; the system never punishes a student automatically.

### Taking an Exam
* System check (camera, internet, browser) and identity verification
* Server controlled timer, autosave every few seconds, recovery after a lost connection
* Single active session per student, flag for review, raise hand
* Submission receipt with a reference code

### Live Monitoring
* Invigilator dashboard powered by SignalR showing each student's status and live flags
* Warn, pause, resume, extend time, force submit and broadcast announcements

### Grading and Results
* Instant grading of objective questions
* Code answers run against hidden test cases in an isolated container
* AI suggested essay scores per rubric criterion, approved by the lecturer
* Answer similarity analysis to detect collusion
* Results chained by hash so any later change is detected
* Appeals, feedback and PDF transcripts with QR code verification

## Tech Stack

| Layer | Technology |
| --- | --- |
| Web | ASP.NET Core 8 Razor Pages, Bootstrap 5, vanilla JavaScript |
| Data | PostgreSQL, Entity Framework Core 8 |
| Auth | ASP.NET Core Identity (cookie authentication, roles, two factor for staff) |
| Realtime | SignalR |
| Background jobs | Hangfire |
| Caching and sessions | Redis |
| PDF | QuestPDF |
| QR codes | QRCoder |
| AI grading | OpenAI or Azure OpenAI API |
| Code sandbox | Docker |
| Logging | Serilog |
| Testing | xUnit, FluentAssertions, Testcontainers |

## User Roles

| Role | Main pages |
| --- | --- |
| Administrator | Users, roles, academic structure, integrity presets, settings, audit log |
| Exam Officer | Scheduling, rooms, eligibility, accommodations, results approval, appeals |
| Lecturer | Question bank, exam builder, grading queue, results, appeals |
| Moderator | Question approval, script moderation |
| Invigilator | Live monitor, help requests, incident reports, attendance |
| Student | My exams, exam room, results, appeals, transcripts, practice exams |
| External Verifier | Public transcript verification page (no login) |

## Project Structure

```
AucaExamPortal/
├── src/
│   ├── AucaExamPortal.Web/              # Razor Pages, SignalR hubs, minimal API endpoints
│   │   ├── Pages/
│   │   │   ├── Admin/
│   │   │   ├── ExamOfficer/
│   │   │   ├── Lecturer/
│   │   │   ├── Moderator/
│   │   │   ├── Invigilator/
│   │   │   ├── Student/
│   │   │   └── Verify/                  # Public transcript verification
│   │   ├── Hubs/                        # ExamMonitorHub
│   │   ├── Endpoints/                   # Autosave and integrity event APIs
│   │   └── wwwroot/js/exam/             # Exam room monitoring scripts
│   ├── AucaExamPortal.Application/      # Services, DTOs, validation, grading logic
│   ├── AucaExamPortal.Domain/           # Entities and enums
│   └── AucaExamPortal.Infrastructure/   # EF Core DbContext, migrations, external services
├── tests/
│   ├── AucaExamPortal.UnitTests/
│   └── AucaExamPortal.IntegrationTests/
├── docs/                                # Proposal, diagrams, user manual
├── docker-compose.yml                   # PostgreSQL and Redis for local development
└── README.md
```

## Getting Started

### Prerequisites

* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
* [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for PostgreSQL, Redis and the code sandbox)
* Visual Studio 2022, VS Code or JetBrains Rider
* Git

### 1. Clone the repository

```bash
git clone https://github.com/<your-org>/AucaExamPortal.git
cd AucaExamPortal
```

### 2. Start PostgreSQL and Redis

```bash
docker compose up -d
```

### 3. Install the EF Core tools

```bash
dotnet tool install --global dotnet-ef
```

### 4. Apply database migrations

```bash
dotnet ef database update --project src/AucaExamPortal.Infrastructure --startup-project src/AucaExamPortal.Web
```

### 5. Run the app

```bash
dotnet run --project src/AucaExamPortal.Web
```

Open **https://localhost:5001** in your browser. The Hangfire dashboard is at **/hangfire** (administrators only).

## Configuration

Settings live in `src/AucaExamPortal.Web/appsettings.json`. Keep secrets out of Git by using **User Secrets** during development:

```bash
cd src/AucaExamPortal.Web
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=auca_exam_portal;Username=postgres;Password=postgres"
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379"
dotnet user-secrets set "OpenAI:ApiKey" "your-api-key"
dotnet user-secrets set "Email:SmtpPassword" "your-smtp-password"
```

| Key | Purpose |
| --- | --- |
| `ConnectionStrings:Default` | PostgreSQL connection |
| `ConnectionStrings:Redis` | Redis connection |
| `OpenAI:ApiKey` | AI essay grading suggestions |
| `Email:*` | SMTP settings for notifications |
| `Sms:*` | SMS gateway settings (optional) |
| `Integrity:SnapshotRetentionDays` | Days before webcam images are deleted |

## Default Accounts

The database is seeded with these accounts in **Development** only. Change the passwords immediately.

| Role | Email | Password |
| --- | --- | --- |
| Administrator | admin@auca.ac.rw | Admin@123 |
| Exam Officer | officer@auca.ac.rw | Officer@123 |
| Lecturer | lecturer@auca.ac.rw | Lecturer@123 |
| Invigilator | invigilator@auca.ac.rw | Invig@123 |
| Student | student@auca.ac.rw | Student@123 |

## Running Tests

```bash
dotnet test
```

Integration tests use Testcontainers, so Docker must be running.

## Git Workflow

* `main` holds stable, demo ready code
* `develop` is where finished features are merged
* Create a branch per feature, for example `feature/question-bank` or `fix/autosave-timeout`
* Open a pull request into `develop` and get at least one teammate to review it
* Write clear commit messages, for example `Add calculated question type`

## Roadmap

* [ ] Project setup, Identity and roles
* [ ] Academic structure and question bank
* [ ] Exam builder, scheduling and integrity policies
* [ ] Exam room, autosave and live monitoring
* [ ] Grading, similarity check and hash chained results
* [ ] Transcripts, reports and notifications
* [ ] Testing and deployment

**Future enhancements:** microphone and gaze tracking, adaptive testing, AI question generator, Moodle integration, French and Kinyarwanda interface.

## Team

| Name | Role | GitHub |
| --- | --- | --- |
| | Team lead | |
| | Backend developer | |
| | Frontend developer | |
| | Database and testing | |

**Supervisor:** 

## License

This project was developed as an academic project at the Adventist University of Central Africa. All rights reserved by the authors unless a license is added.
