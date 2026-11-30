# Security and UX audit

Date: 30 November 2026. Commit audited: `bdb1f35` on `main`.

## How it was checked

* **Code review** of every page handler (57 pages), the SignalR hub (6 methods), the public logo endpoint, the Application services behind them, startup configuration, Docker files and settings.
* **Attacks on the running app** with scripted requests: anonymous access, a student opening staff pages, other students' transcripts, attempts and appeals, an invigilator opening sessions they do not supervise, a lecturer opening a course they do not teach, forms without anti forgery tokens, open redirects after sign in, account enumeration, rate limits, error pages, response headers and cookie flags.
* **Dependency scan** with `dotnet list package --vulnerable --include-transitive`.
* **Accessibility and layout** with axe-core (WCAG 2.1 A and AA plus best practice) on 33 pages for all six roles, at 1366 and 390 pixels wide, plus the exam room, keyboard tab order, and the exam room losing its connection.

Not done: a load test, a scan with OWASP ZAP or CodeQL, and a review by a person outside the team. Run them before real students use the portal; the expected scanner results are listed at the end.

## Summary

| Area | Result |
| --- | --- |
| Access control | All 27 cross-role and cross-account attempts were refused |
| Injection and XSS | No raw SQL, no `Html.Raw`, no `innerHTML` in any script, strict Content Security Policy |
| CSRF | Every POST without a token was rejected with 400, sign out is POST only |
| Packages | No known vulnerable packages, direct or transitive |
| Findings | 1 high, 4 medium, 5 low, 2 informational |
| Accessibility | 2 serious and 2 moderate rule failures, no page scrolls sideways on a phone |

## Findings

### H1. Administrators hold every staff role, which breaks separation of duties

**Where:** [Roles.cs:16](../src/AucaExamPortal.Domain/Users/Roles.cs), [AdministratorRoles.cs](../src/AucaExamPortal.Web/Identity/AdministratorRoles.cs), [CourseService.cs:31](../src/AucaExamPortal.Application/Academic/CourseService.cs)

Every administrator sign in also carries Exam officer, Lecturer, Moderator and Invigilator, and `CanTeachAsync` treats an administrator as teaching every course. One administrator account can therefore write questions for any course, grade essays and record totals, decide appeals with a corrected mark, publish results and monitor any exam. Each action is in the audit log and the results chain stays intact, so nothing is hidden, but the README, the user manual and the demo walkthrough all state that no single person controls an exam and that an administrator cannot change a mark. A reviewer will test that claim first.

**Fix:** remove Lecturer (and preferably Exam officer) from `GrantedToAdministrators`, so administrators manage people and settings and give themselves a staff role explicitly when needed. Or, if the team wants administrators to keep these powers, correct the documentation so it matches.

### M1. Anyone can lock a student out right before an exam

**Where:** [Login.cshtml.cs:40](../src/AucaExamPortal.Web/Pages/Account/Login.cshtml.cs), lockout settings in [DependencyInjection.cs:31](../src/AucaExamPortal.Infrastructure/DependencyInjection.cs)

Student emails follow a public pattern (`s` plus the student number). Five wrong passwords lock that account for 10 minutes, so someone can keep a classmate out of an exam. The new per address limit slows this to 10 accounts per address every 15 minutes, but it does not stop it from several addresses.

**Fix:** keep lockout, but make it hurt the attacker more than the student: lock per account and address together, or show a delay instead of a lockout for students during their exam window. The invigilator can already extend time, so also add a way for the invigilator to unlock a student from the monitor.

### M2. Temporary and first passwords never have to be changed

**Where:** [UserService.cs:67](../src/AucaExamPortal.Application/Users/UserService.cs), [DatabaseInitializer.cs:42](../src/AucaExamPortal.Infrastructure/Seeding/DatabaseInitializer.cs), [docker-compose.yml](../docker-compose.yml)

After an administrator resets a password, the administrator knows it and the user is never asked to change it. The first administrator is created from `Bootstrap:AdminPassword`, and `docker-compose.yml` ships `ChangeMe@2026` as that password; anyone who deploys the file as it is gets a known administrator password that also never has to change.

**Fix:** add a "must change password" flag set on reset and on bootstrap, and send the person to Change password after sign in until they do.

### M3. Restarting the container signs everyone out

**Where:** [Program.cs](../src/AucaExamPortal.Web/Program.cs) (no `AddDataProtection`)

Sign in cookies and form tokens are protected with keys that ASP.NET Core keeps inside the container. A rebuild or redeploy creates new keys, so every user is signed out and any open form, including an exam in progress, fails its next save until the student signs in again. Two copies of the app could never run side by side.

**Fix:** `services.AddDataProtection().PersistKeysToDbContext<AppDbContext>()` (one table) or keys on a mounted volume, plus `SetApplicationName("AucaExamPortal")`.

### M4. A student can send fake flags to another exam's invigilator

**Where:** [Attempt.cshtml.cs:176](../src/AucaExamPortal.Web/Pages/Student/Attempt.cshtml.cs)

The flag is saved against the student's own attempt, but the live notification goes to the session number the browser sent, not the session of that attempt. A student who edits the request can make text of their choosing appear on the monitor of any exam. There is also no limit on how many flags one attempt can report, so a script can flood the invigilator's screen and the database.

**Fix:** notify `ExamMonitoringHub.SessionGroup(attempt.ExamSessionId)` using the session the service found, and cap flag reports per attempt (for example 1 per second, 500 per attempt).

### L1. "Keep me signed in" on shared lab computers

**Where:** [Login.cshtml](../src/AucaExamPortal.Web/Pages/Account/Login.cshtml)

The option keeps the sign in for 8 hours after the browser closes. In a computer lab the next student can open the browser already signed in as the previous one.

**Fix:** hide the option on campus addresses, or shorten persistent sign in to the length of one exam and sign out on submit.

### L2. Two response headers scanners will report

**Where:** [SecurityHeaders.cs](../src/AucaExamPortal.Web/SecurityHeaders.cs)

`Permissions-Policy` is missing, and every response says `Server: Kestrel`.

**Fix:** add `Permissions-Policy: camera=(), microphone=(), geolocation=(), payment=()` and set `options.AddServerHeader = false` on Kestrel.

### L3. Any host name is accepted

**Where:** [appsettings.json](../src/AucaExamPortal.Web/appsettings.json) `"AllowedHosts": "*"`

The verification link printed in transcript QR codes is built from the request's host name. Behind a proxy that passes any host through, a crafted host could end up in a transcript link.

**Fix:** set `AllowedHosts` to the real domain in production (document it in deployment.md).

### L4. The database login in Docker is `sa`

**Where:** [docker-compose.yml](../docker-compose.yml)

The app connects as the SQL Server system administrator. Fine on a laptop, too much on a server.

**Fix:** in deployment.md, create a login that owns only `auca_exam_portal` and use it in the connection string.

### L5. Two statements in the docs are wrong

* [architecture.md](architecture.md) says only invigilators and the exam office see flags. Administrators also see them (see H1). The user manual is right.
* The demo walkthrough in the README answers "Can an administrator change a mark?" with "No". Today the answer is yes, through grading or an appeal, and it is logged (see H1).

### I1. Exam room protections run in the browser

Blocking copy, paste and developer tools is done by the page and can be bypassed by a determined student. The docs already say this and treat flags as signals for the invigilator. No change needed; keep saying it.

### I2. The public Verify page shows a student's name and marks

Anyone with a transcript code sees what the transcript contains. That is the purpose. Codes are 12 characters from a cryptographic random generator and the page is limited to 20 checks a minute per address, so codes cannot be guessed.

## What passed

* Anonymous users reach only sign in, Verify and the logo. Everything else redirects to sign in, including the SignalR hub.
* A student opening admin, exam office, lecturer, moderator, invigilator and conduct pages gets Access denied (10 of 10).
* A student opening another student's transcript download gets 404, and another student's exam attempt shows "This exam attempt is not available".
* An invigilator opening the monitor, attendance or incident pages of an exam they do not supervise is refused (3 of 3), and cannot open results or conduct reports for it.
* A lecturer opening the question bank of a course they do not teach gets 404, and the Add question form only lists their own courses.
* Answers are checked against the student's own paper, options against the question, text is capped at 10,000 characters, and nothing is accepted after the server's deadline.
* The paper sent to the browser (`PaperQuestionDto`, `PaperOptionDto`) has no correct answers, accepted answers or tolerances, and the exam page never renders them. Session tokens are 32 random bytes and a second device ends the first.
* Sign in after `?ReturnUrl=https://evil.example` goes to `/`. Unknown and real emails get the same error message.
* Cookies are `secure`, `httponly`, `samesite=lax`. Signed in pages send `Cache-Control: no-store`. HSTS is on outside Development.
* Content Security Policy allows only the portal's own scripts, no inline script, no framing, no plugins.
* Error pages show no stack traces. Logo uploads are checked by file signature, not only by the declared type, and limited to 1 MB.
* Verify returns 429 after 20 requests a minute. Failed sign ins pause after 50 per address in 15 minutes.
* Passwords: at least 8 characters with upper case, lower case, a digit and a symbol; the setting cannot go below 8. Codes, tokens, temporary passwords and paper shuffles use `RandomNumberGenerator`.
* The Docker image runs as the non-root `app` user.

## UX and accessibility

| # | Severity | Issue | Where | Fix |
| --- | --- | --- | --- | --- |
| U1 | Serious | On a phone the account menu button shows only initials, so screen readers announce it with no name. Affects every page. | [_Layout.cshtml:98](../src/AucaExamPortal.Web/Pages/Shared/_Layout.cshtml) | Add `aria-label="Account menu"` to the `summary` |
| U2 | Serious | The audit log table scrolls sideways but cannot be reached with the keyboard. | [AuditLog.cshtml:33](../src/AucaExamPortal.Web/Pages/Admin/AuditLog.cshtml) | `tabindex="0"`, `role="region"` and an `aria-label` on `.table-wrap` |
| U3 | Moderate | The exam room has no `main` landmark, so screen reader users cannot jump to the questions by landmark. | [Attempt.cshtml:111](../src/AucaExamPortal.Web/Pages/Student/Attempt.cshtml) | Wrap the paper in `<main>` |
| U4 | Moderate | Before the first answer, the exam header says "Not saved yet", which reads like an error. | [Attempt.cshtml:82](../src/AucaExamPortal.Web/Pages/Student/Attempt.cshtml) | "No answers yet" |
| U5 | Minor | Radio buttons and checkboxes are 18 px on a phone, under the 24 px target size. Their labels are clickable, so they are usable, but attendance (75 per page) and the conduct decision are fiddly. | site.css | Make the whole row the target, as the exam room options already do |
| U6 | Minor | The demo practice test calls its first part "Short answers" but it starts with multiple choice questions. | [DemoActivitySeeder.cs:268](../src/AucaExamPortal.Infrastructure/Seeding/DemoActivitySeeder.cs) | Rename the part |

Also checked and fine: no page scrolls sideways at 390 px; every page has one `h1` and a specific title; keyboard order in the exam room starts with "Skip to the questions", then the progress button, then the answers, with a visible focus ring on each option; the timer, autosave and invigilator messages are announced to screen readers; with the connection cut, the exam room says "Not saved yet. Trying again" and saves the answer once the connection returns; pages load in 0.6 to 1.1 seconds on a development build.

## What scanners will probably report

* **OWASP ZAP:** missing `Permissions-Policy` and the `Server` header (L2).
* **Code scanners such as CodeQL:** the session number taken from the browser in M4.
* **axe or Lighthouse:** U1 to U3.
