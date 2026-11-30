# Team Guide: How We Build the AUCA Exam Portal

Every team member reads this before writing code. Every pull request is reviewed against it. If a rule here is wrong, open a pull request to change the rule. Do not quietly ignore it.

The goal is simple: when someone opens any file in this project, it should look like one careful person wrote it, and every one of us should be able to explain any line of it at the final defense.

## Table of Contents

* [1. Golden Rules](#1-golden-rules)
* [2. Who Owns What](#2-who-owns-what)
* [3. Architecture Rules](#3-architecture-rules)
* [4. C# and Backend Rules](#4-c-and-backend-rules)
* [5. Database Rules](#5-database-rules)
* [6. Security Rules](#6-security-rules)
* [7. Frontend Rules](#7-frontend-rules)
* [8. Writing Rules (UI text, comments, docs)](#8-writing-rules-ui-text-comments-docs)
* [9. Testing Rules](#9-testing-rules)
* [10. Git Rules](#10-git-rules)
* [11. Using AI Tools](#11-using-ai-tools)
* [12. Slop Checklist](#12-slop-checklist)
* [13. Definition of Done](#13-definition-of-done)

## 1. Golden Rules

1. **You own every line you commit.** If you cannot explain why a line exists, delete it or ask before you commit.
2. **Simple beats clever.** Write the most boring code that solves the problem. Add structure only when a second real use appears.
3. **Copy the existing pattern.** Before writing something new, find how the project already does it and do it the same way. Three styles of the same thing is worse than one imperfect style.
4. **The server is the source of truth.** Timers, scores, deadlines and permissions are decided on the server. The browser only displays them.
5. **Never punish a student automatically.** Integrity signals are flags for a human to review. No code path may fail, block or penalize a student on an integrity signal alone.
6. **Small pull requests.** One feature or fix per pull request. Aim for under 400 changed lines.

## 2. Who Owns What

| Area | Owner | Main folders |
| --- | --- | --- |
| Platform and Results: setup, Identity, roles, academic structure, admin, audit log, scheduling, results, hash chain, appeals, transcripts, notifications, deployment | Person 1 (lead) | `Pages/Admin`, `Pages/ExamOfficer`, `Pages/Verify`, and `Results`, `Appeals` and `Transcripts` under `Pages/Student` |
| Questions and Grading: question bank, moderation, exam builder, paper generation, auto grading, essay grading | Person 2 | `Pages/Lecturer`, `Pages/Moderator` |
| Exam Room and Integrity: student pages, exam room, autosave, timer, integrity policies and scripts, live monitoring | Person 3 | `Pages/Student`, `Pages/Invigilator`, `Hubs`, `Endpoints`, `wwwroot/js/exam` |

Owners decide how their area works. Anyone may fix a bug anywhere, but the owner reviews it.

Shared files (Domain entities, `AppDbContext`, `Program.cs`, the layout, `site.css`) need approval from the lead before merging.

## 3. Architecture Rules

The backend has four application projects under `backend/src`, with tests under `backend/tests`. The Next.js application lives separately in `frontend`. The solution and build configuration live in `backend`, and the repository root holds no files. Dependencies point inward only.

```
Web  ──►  Application  ──►  Domain
 │              ▲
 └──►  Infrastructure
```

| Project | Contains | May reference |
| --- | --- | --- |
| `Domain` | Entities, enums, value objects, domain rules | Nothing |
| `Application` | Services, DTOs, input models, interfaces for outside things (database, current user, email) | `Domain` |
| `Infrastructure` | `AppDbContext`, migrations, Identity, seeding, email, PDF generation | `Application`, `Domain` |
| `Web` | Razor Pages, SignalR hubs, minimal API endpoints, static files | `Application`; `Infrastructure` only in `Program.cs` for registration |

**Rules**

* **PageModels are thin.** A handler binds input, checks `ModelState`, calls one Application service, and returns a result. No business logic and no `AppDbContext` in PageModels.
* **Business rules live in Application or Domain.** "A student cannot start an exam before its start time" belongs in a service or entity, never in a `.cshtml` file or JavaScript.
* **Organize by feature inside each project.** The features are `Academic`, `Users`, `Auditing`, `Notifications`, `Scheduling`, `QuestionBank`, `Exams`, `Attempts`, `Integrity`, `Grading` and `Results`. The same names are used in Domain, Application and Infrastructure. Do not create folders named `Helpers`, `Utils` or `Misc`.
* **Features talk through services.** One feature uses another only through its public Application service, for example Attempts asks `ExamPaperService` for a paper. It never queries another feature's tables directly.
* **A feature writes only its own tables.** If Grading needs to change an attempt, it calls the Attempts service.
* **The services other features call are listed in [docs/integration.md](../backend/docs/integration.md).** Read it before connecting to Scheduling or Results.
* **No generic repository over EF Core.** `DbContext` already is a unit of work. Application talks to the database through `IAppDbContext`.
* **No MediatR, no AutoMapper.** Plain services and hand written mapping (usually a `Select` projection) keep the code easy to follow.
* **An interface needs a reason.** Create one only for things outside our process (database, current user, email) or when two real implementations exist.
* **No new NuGet or npm package without lead approval.** Check first whether .NET or an existing package already does the job.

## 4. C# and Backend Rules

### Settings (enforced by the build)

`Directory.Build.props` and `.editorconfig` turn these rules into build errors, so code that breaks them does not compile. Never disable a rule to make the build pass. Fix the code, or propose a rule change to the lead.


* `<Nullable>enable</Nullable>`
* `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`
* `<ImplicitUsings>enable</ImplicitUsings>`
* File scoped namespaces, unused `using` directives, unused private members and the naming rules below

### Naming

| Thing | Style | Example |
| --- | --- | --- |
| Classes, methods, properties | PascalCase | `ExamPaperService`, `GeneratePaperAsync` |
| Local variables, parameters | camelCase | `attemptId` |
| Private fields | `_camelCase` | `_db` |
| Constants and static readonly fields | PascalCase | `MaxCodeLength` |
| Interfaces | `I` prefix | `IClock` |
| Async methods | `Async` suffix | `SubmitAttemptAsync` |
| DTOs | What it is, plus `Dto` | `ExamSummaryDto` |
| Page input models | `InputModel` nested in the PageModel | `CreateModel.InputModel` |

**Names must say what the thing is in exam terms.** Use the words a lecturer would use: `attempt`, `paper`, `section`, `invigilator`, `accommodation`.

Banned names: `data`, `result` (when it is not a `Result<T>`), `info`, `temp`, `obj`, `item` (outside a short lambda), `manager`, `helper`, `util`, `handler` (for things that are not handlers), and names that repeat the type such as `userObject`, `examList`, `questionArray`.

### Methods and classes

* A method does one thing. If you need the word "and" to describe it, split it.
* Aim for methods under 30 lines and classes under 300. Going over needs a reason in the pull request.
* Return early instead of nesting `if` blocks.
* No dead code, no commented out code. Git remembers it.
* No `#region`.

### Async

* Async all the way down. Never use `.Result`, `.Wait()` or `async void` (except event handlers).
* Every async method that touches the database or network accepts a `CancellationToken` and passes it on.

### Errors

* **Expected failures** (exam not open yet, time is up, question not approved) return a `Result` or `Result<T>` with a clear message. They are not exceptions.
* **Bugs and outages** throw and are caught by the global exception handler, which logs them and shows a friendly error page.
* **Never** write `catch (Exception) { }` or a catch that only logs and carries on. Catch only an exception you can actually handle.
* The one exception is the loop of a background worker (`ExpiredAttemptWorker`, `EmailOutboxWorker`). An exception escaping that loop would stop the whole app, so each round logs the error and the next round tries again. Keep that catch around the round only, and let cancellation through.
* Do not add null checks on values the compiler already guarantees are not null.

### Time

* Store every time in UTC (`DateTimeOffset`).
* Display times in `Africa/Kigali` with the format `18 Nov 2026, 14:30`.
* Never call `DateTime.Now` or `DateTime.UtcNow` directly. Inject `TimeProvider` so timers and deadlines can be tested.

### Logging

* Use Serilog structured logging with templates: `_logger.LogInformation("Attempt {AttemptId} submitted", attemptId)`.
* Never use string interpolation in log messages.
* Never log passwords, tokens, answers or personal data beyond IDs.
* No `Console.WriteLine` in committed code.

## 5. Database Rules

* **Reads use `AsNoTracking()` and project with `Select` into a DTO.** Do not load whole entities just to show a list.
* **Watch for N+1 queries.** No database calls inside a loop. Use `Include` or a projection.
* **Paginate every list** that can grow (questions, students, results).
* **Add an index** for every column you filter or sort on often, in the entity configuration.
* **Configure entities with `IEntityTypeConfiguration<T>`**, one file per entity in `Infrastructure/Persistence/Configurations`. No data annotations on Domain entities.
* **Migrations**
  * Pull `develop` before you create a migration.
  * Name it for what it does: `AddQuestionTags`, not `Update2`.
  * Never edit a migration that has been merged. Create a new one.
  * If two migrations conflict, the later pull request deletes its migration, rebases and regenerates it.
* Results, submissions and audit entries are never hard deleted.

## 6. Security Rules

* **Every page folder has an authorization policy** set in `Program.cs` with `AuthorizeFolder`. Only `Verify` and the login pages allow anonymous access.
* **Check ownership, not just role.** A student loading `/Student/Attempt/42` must own attempt 42. A lecturer may only edit questions in their own courses. Write a test for this on every page that takes an ID.
* **Never trust the browser** for time left, score, question order, correct answers or integrity policy. Correct answers are never sent to the browser.
* Keep antiforgery tokens on every form and every autosave or integrity POST.
* **No secrets in Git.** Use User Secrets locally and environment variables in deployment. If a secret is committed by mistake, tell the lead immediately so it can be rotated.
* No raw SQL with string building. If raw SQL is truly needed, use `FromSql` with parameters.
* Every staff action that changes an exam, a question, a policy or a result writes an audit log entry.

## 7. Frontend Rules

This is a tool that students use under stress and staff use every day. It should feel calm, clear and trustworthy, like a good university system, not like a startup landing page.

### Design system

* **All colors, font sizes, spacing and radii come from CSS variables** in `wwwroot/css/tokens.css`. No raw hex values or pixel sizes anywhere else.
* **Brand colors come from the official AUCA logo.** One primary color, one accent, a tinted neutral scale, and fixed colors for success, warning and danger. Neutrals are slightly tinted, never pure `#000` or `#fff`.
* **One font family for the interface, one monospace font only for code answers.** Chosen once by the lead and set in `tokens.css`. Use at least three weights or sizes to build hierarchy.
* **Spacing follows a scale** (4, 8, 12, 16, 24, 32, 48). Related things sit close together, unrelated things further apart. Do not use the same padding everywhere.
* **Bootstrap 5 is our base, but customized.** Override its variables in `tokens.css` so the site does not look like a default Bootstrap demo.
* No inline `style` attributes. No `<style>` blocks inside pages.

### Banned visual patterns (these make a site look AI generated)

* Purple or blue to purple gradients, gradient text, neon glows, cyan on dark backgrounds
* Glassmorphism (blurred glass cards), glowing borders, decorative blobs or aurora backgrounds
* A thick colored border on one side of a rounded card
* Wrapping every block in a card, or cards inside cards
* A large rounded icon above every heading
* Rows of three identical "icon, title, text" boxes
* Big number dashboards with tiny decorative charts that show no real data
* Centering everything. Left align text and forms by default.
* Emoji in the interface
* Bouncy or elastic animations, animations on every hover, or animating width, height or margin
* Generic stock illustrations or AI generated images

### Layout and components

* **One primary button per screen.** Secondary actions use outline or link buttons.
* **Tables for tabular data** (students, results, questions). Not cards.
* **Use a modal only** for a short confirmation. Forms get their own page.
* **Every list has a useful empty state** that says what to do next: "No questions yet. Add your first question to this course."
* **Mobile:** students must be able to view their exams, results and appeals on a phone. Do not hide features on small screens. Staff pages may target laptops.

### The exam room (strictest rules)

* No animation at all, except the autosave indicator.
* Question text at least 18px, line height at least 1.5, high contrast.
* The timer is always visible. It changes to the warning color at 10 minutes and to the danger color at 2 minutes. It does not flash or shake.
* Autosave status is always shown in words: "Saved 14:32" or "Not saved. Retrying…"
* Nothing on the screen may cover the question or the answer field.

### Accessibility

* Every input has a visible `<label>`. Placeholder text is not a label.
* Text contrast at least 4.5:1. Check with the browser DevTools.
* Everything works with the keyboard and focus is always visible.
* Do not use color alone to show meaning. Add text or an icon.
* Images have `alt` text. Icon only buttons have `aria-label`.

### JavaScript

The migration client in `frontend` uses Next.js with strict TypeScript and React components, as selected for the API migration. Keep its styles in the existing design system and its business decisions on the ASP.NET Core server. The vanilla JavaScript module rules below continue to apply to the retained Razor Pages. See `docs/next-migration.md` before moving a workflow.

* Vanilla JavaScript as ES modules, one file per page or feature in `wwwroot/js`. No inline `<script>` blocks, no `onclick` attributes.
* No jQuery for new code.
* No `console.log` in committed code.
* Every `fetch` handles failure and shows the user what happened.

## 8. Writing Rules (UI text, comments, docs)

### Interface text

* **Buttons say verb plus object:** "Submit exam", "Approve question", "Publish results". Never "OK", "Submit", "Yes" or "Click here".
* **Errors say what happened and how to fix it**, without blaming the user: "Your answer could not be saved because the connection dropped. We will retry automatically." Never "Something went wrong" or "Invalid input".
* Plain, calm sentences. No exclamation marks, no emoji, no "Oops!".
* No filler words: seamless, robust, leverage, empower, elevate, delve, cutting edge, effortless, unlock.
* A heading is not followed by a sentence that repeats it.
* Do not use long dashes (—) in UI text or documentation. Use a full stop or a comma.

### Code comments

* **Comment why, never what.** The code already says what it does.
* Bad: `// Loop through questions` above a `foreach`.
* Good: `// Shuffle after selection so every student gets the same number of hard questions.`
* No XML doc comments that repeat the method name (`/// <summary>Gets the exam.</summary>` on `GetExamAsync`). XML docs only on public Application service methods whose behavior is not obvious.
* No labels after closing braces (`// end if`).
* `TODO` is allowed only with an issue number: `// TODO(#42): support calculated questions`. Nothing merges to `main` with a `TODO` that has no issue.

## 9. Testing Rules

* **Grading logic has unit tests for every question type**, including partial marks, empty answers and boundary values. This is the code that decides students' grades.
* **Every service method that takes an ID has a test** proving another user cannot read or change it.
* Test names follow `Method_Scenario_ExpectedResult`: `Grade_NumericAnswerWithinTolerance_AwardsFullMarks`.
* **Test behavior, not implementation.** Assert on outcomes (score, status, saved rows), not on which private method was called.
* Mock only things outside our process (email, current user, clock). For database tests use SQLite in memory with the real `AppDbContext`, never mocked `DbSet`s. See `backend/tests/AucaExamPortal.UnitTests/TestDatabase.cs`.
* No test that only asserts "does not throw". No test that copies the production calculation to compute its expected value. Write the expected value by hand.
* `dotnet test` must pass before you open a pull request.

## 10. Git Rules

### Branches

* `main`: stable, demo ready. Protected. Only the lead merges from `develop`.
* `develop`: finished features. Protected. Merged through pull requests only.
* Feature branches from `develop`: `feature/question-bank`, `fix/autosave-timeout`, `chore/update-packages`.
* Delete your branch after it merges.

### Commits

* Present tense, imperative, under 72 characters: `Add numeric question tolerance`, `Fix timer drift after reconnect`.
* One logical change per commit. Do not mix a feature with formatting changes.
* Banned messages: `update`, `fix`, `changes`, `wip`, `final`, `final2`.
* **No AI attribution lines.** Do not add `Co-Authored-By` lines for any AI tool, and do not write "generated by" notes in commits, code or pull requests. The commit author is the person responsible for the code.
* Never commit `bin/`, `obj/`, `.vs/` or any file containing a real password or key.

### Pull requests

* Title written like a commit message.
* The description says what changed, why, and how to test it. Add screenshots for any UI change.
* Link the issue: `Closes #12`.
* At least one approval before merging. Review rotation: Person 1 reviews Person 2, Person 2 reviews Person 3, Person 3 reviews Person 1.
* The author resolves every review comment, either by changing the code or by replying with a reason.
* Squash merge into `develop`.

### Reviewing

When you review, check the [Slop Checklist](#12-slop-checklist) and [Definition of Done](#13-definition-of-done). Ask questions when you do not understand something. "Why is this here?" is a valid review comment.

## 11. Using AI Tools

AI tools are allowed. They are not responsible for the code. You are.

* **Read and understand everything an AI tool gives you before committing it.** If you cannot explain it at the defense, it does not go in.
* **Give the tool this file** as context so its output follows our rules.
* **Generate small pieces,** one method or one page at a time. Never generate a whole feature in one prompt.
* **Cut the output down.** AI output usually has too many comments, too much defensive code, extra abstractions and edge cases that will never happen. Remove them.
* **Check every library and API it uses actually exists** in the version we use.
* **Never paste secrets, real student data or connection strings** into an AI tool.
* No AI attribution in commits (see [Git Rules](#10-git-rules)).

## 12. Slop Checklist

Run through this before opening a pull request. Reviewers check it too.

**Backend**

* [ ] No comments that narrate the code
* [ ] No vague names (`data`, `info`, `temp`, `helper`, `manager`)
* [ ] No interface or wrapper class with a single use and no reason
* [ ] No `catch` that swallows or only logs
* [ ] No null checks on values that cannot be null
* [ ] No unused `using`, variable, method or file
* [ ] No duplicated logic. Search for an existing method before writing a new one
* [ ] No new package without approval
* [ ] No `Console.WriteLine`, no commented out code
* [ ] No `DateTime.Now`
* [ ] Ownership checked on every ID from the URL or form

**Frontend**

* [ ] No raw colors or sizes outside `tokens.css`
* [ ] None of the [banned visual patterns](#banned-visual-patterns-these-make-a-site-look-ai-generated)
* [ ] Only one primary button on the screen
* [ ] Buttons say verb plus object
* [ ] Errors say what happened and what to do
* [ ] Empty states tell the user the next step
* [ ] Works with keyboard only
* [ ] Checked on a phone width (student pages)
* [ ] No `console.log`, no inline scripts or styles

**Tests**

* [ ] Tests check outcomes, not implementation
* [ ] Expected values written by hand
* [ ] No "does not throw" only tests

## 13. Definition of Done

A task is done only when all of these are true:

1. It works on your machine from a fresh database (`dotnet ef database update`).
2. `dotnet build` has zero warnings and `dotnet test` passes.
3. It follows every rule in this guide, and the Slop Checklist is clean.
4. Authorization and ownership are enforced and tested.
5. UI changes are checked at laptop width and phone width (for student pages).
6. The pull request is reviewed, approved and merged into `develop`.
7. The issue is closed and the README roadmap is updated if a milestone finished.
