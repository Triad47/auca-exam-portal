# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

AUCA (Adventist University of Central Africa) staff and students, using the portal for real exams, not a demo.

* Administrator: manages users, roles, faculties, departments, courses and settings.
* Exam officer: schedules sessions, rooms, invigilators and extra time, publishes results, decides appeals, checks the results record.
* Lecturer: writes questions, builds exams for scheduled sessions, grades essays.
* Moderator: approves questions before they can be used in an exam.
* Invigilator: watches a live session, warns students, extends time, reviews integrity flags.
* Student: sits exams under monitored conditions, reads results, appeals, requests transcripts.
* External verifier: anyone checking a transcript on the public page, without signing in.

Every role must have the full experience on a phone as well as on a laptop.

## Product Purpose

Run AUCA examinations end to end: question bank, moderation, exam building, scheduling, sitting, grading, publishing and verifying results. Success is staff finishing each job without help and students sitting exams without the system adding stress.

## Positioning

Results are append only and chained by hash, so any mark changed outside the portal is detectable. Transcripts carry a QR code that anyone can verify. Integrity signals are flagged for human review and the system never punishes a student automatically.

## Operating Context

* Exam flow: exam officer schedules a session, lecturer writes questions, moderator approves them, lecturer builds and publishes the exam, students sit it when the session opens, objective answers grade instantly, lecturers grade essays, the exam officer publishes results.
* Students sit exams under time pressure, often on unreliable connections. The exam room autosaves and recovers after a lost connection.
* Integrity level per session (Low, Medium, High) is set by the exam officer and locks once the session starts.

## Capabilities and Constraints

* ASP.NET Core 8 Razor Pages, Bootstrap 5, vanilla JavaScript ES modules, PostgreSQL, SignalR.
* Team rules in CONTRIBUTING.md are binding: architecture, design system, banned visual patterns, interface writing rules, exam room rules, accessibility.
* No new packages without approval.

## Brand Commitments

* AUCA identity: logo blue #005cbb, deep navy, Source Sans 3. Defined in `wwwroot/css/tokens.css`.
* Feel: calm, clear and trustworthy, like a good university system, not a startup landing page (CONTRIBUTING.md section 7).
* Interface text: verb plus object on buttons, errors explain the fix, no emoji, no exclamation marks, no long dashes.

## Evidence on Hand

* Development seed data in `src/AucaExamPortal.Infrastructure/Seeding/`. It is demo data only; no real student data may be used or invented as real.

## Product Principles

1. Calm under pressure: the exam room never adds stress or covers the question.
2. Every screen says what needs doing next, for that role, today.
3. Nothing punishes automatically; people decide, the system records.
4. Trust is provable: marks and transcripts can be checked by anyone.

## Accessibility & Inclusion

Visible labels on every input, text contrast at least 4.5:1, full keyboard use with visible focus, meaning never shown by color alone (CONTRIBUTING.md section 7).
