# Security and UX audit

Date: 30 November 2026. Commit audited: `bc57796` on `main` (ASP.NET Core 10 backend with the new API, Next.js 16 frontend, retained Razor Pages). This replaces the audit of `bdb1f35`; that version is in the Git history.

## How it was checked

* **Code review** of everything that changed since the last audit: the API controllers, the sign in endpoints, the API anti forgery filter, the rate limits, startup configuration, the Next.js pages, components, `proxy.ts` and `next.config.ts`. Earlier findings were checked again against the current code.
* **Proxy behaviour, tested live.** Next.js was built and run in production mode in front of a small server that prints every header it receives, to see exactly what the backend gets for each visitor.
* **Existing automated tests:** the 26 API tests (anonymous access, wrong roles, CSRF, validation, duplicates, distant pages, the integrity report limit) and 265 unit tests all pass.
* **Dependency scans:** `dotnet list package --vulnerable --include-transitive` and `npm audit --omit=dev`. Both found nothing.

Not done this time: attacks on the running backend with a database, an accessibility scan of the new Next.js pages, and a load test. LocalDB could not be started from the audit tool on this computer. Run `backend/tests/security` and an axe scan against a running copy before release.

## Summary

| Area | Result |
| --- | --- |
| API access control | Covered by passing tests: 401 for anonymous, 403 for other roles, no redirects on the API |
| CSRF | Every API write needs a token tied to the browser and the signed in user |
| Packages | No known vulnerable packages in .NET or npm |
| Findings | 3 high, 2 medium, 6 low, 1 informational |
| Since the last audit | 6 items fixed, 1 earlier finding withdrawn as wrong |

## Status after the fixes

Every finding below was addressed in the commit after `bc57796`. The findings are kept as they were found, so this table is the current state.

| Finding | Status | What changed | How it was checked |
| --- | --- | --- | --- |
| H1 Visitor address | Fixed | Next.js removes `X-Forwarded-For`, `X-Forwarded-Proto`, `X-Real-IP` and `Forwarded` from every request unless `PORTAL_BEHIND_PROXY=true`, which deployment.md now requires together with an HTTPS proxy in front. Note: `npm run start` already listens on `127.0.0.1` only, so in practice the forged header needed someone to expose Next.js directly | Live: forged headers no longer reach the backend; with `PORTAL_BEHIND_PROXY=true` the proxy's headers do |
| H2 Internal address in redirects and QR codes | Fixed | The backend accepts `X-Forwarded-Host` for names listed in `ReverseProxy:AllowedHosts` (Development lists `localhost` and `127.0.0.1`). Other names are ignored, so a visitor cannot put their own site into a transcript | Live through Next.js: a signed out visit to `/Admin/Users` on `127.0.0.1:3012` now redirects to `http://127.0.0.1:3012/Account/Login...` instead of the backend's port; a forged `Host` or `X-Forwarded-Host` of `evil.example` is ignored. Transcript links use the same host value but were not downloaded, because that needs a database |
| H3 Administrator roles | Documented | The team keeps the roles on purpose. README, user manual and architecture now say what administrators can do and that it is logged | Docs read |
| M1 Lockout of a student | Fixed | 5 wrong passwords pause that account only from that network for 10 minutes. The account wide lockout now needs 20, and a password reset ends it | New API tests: a paused account still signs in from elsewhere and is not locked |
| M2 Temporary passwords | Fixed | Reset, new accounts and the first administrator get a "must change password" mark. Until it is changed, every page sends the person to Account settings and the API answers 403 `auth.password_change_required`. The new password must differ from the old one | New API test |
| L1 Keys in Docker | Fixed | Compose mounts a `dataprotection-keys` volume, and the image creates `/keys` for the non-root user | Not run: Docker is not installed here |
| L2 Messages reveal accounts | Fixed | Locked and deactivated messages are shown only to someone who typed the right password; everyone else gets the same answer as for an unknown email | New API test |
| L3 API sign in not logged | Fixed | Both sign in pages share `PortalSignIn`, which logs every refusal | Code |
| L4 Any host name | Fixed with H2 | Public names go in `ReverseProxy:AllowedHosts`; deployment.md explains why `AllowedHosts` stays open behind Next.js | Code, live |
| L5 Setup details | Fixed | "Keep me signed in" removed, so closing the browser signs out. `PORTAL_API_ORIGIN` is required (no port 5000 default) and CI sets it. Next.js files send `X-Content-Type-Options`. deployment.md shows how to create a restricted SQL login | Live and build |
| L6 Wrong docs | Fixed | README Q&A, user manual and architecture corrected | Docs read |
| U1 | Fixed with H2 | | |
| U2 Course filter | Fixed | The label and the empty message say it filters the page shown when there is more than one page | Typecheck and build |
| U3 Mixed old and new pages | Not changed | Part of the migration | |
| U4 Exam room landmark | Fixed | The paper is inside `<main>` | Build |
| U5 "Not saved yet" | Fixed | Now "No answers yet" | Build |
| U6 Demo section name | Fixed | "Part A: Objective questions", in the seeder and in the SQL script | Build |

After the fixes: `dotnet build` has 0 warnings, all 295 backend tests pass (30 API, 265 unit), and the frontend typecheck and production build pass.

## Penetration test preparation (7 December 2026)

A review aimed at what outside testers do: scanners, verb and header tampering, browser developer tools, and cross site attacks on the live monitor. Commit audited: `1d18e13`, which adds Swagger UI and the Docker deployment.

**Checked and found sound:** every service checks role and ownership again (attempts, grading, appeals, conduct reports, search, transcripts). The exam paper sent to a student has no answer keys, and the server checks the owner, session token, deadline and that each option belongs to the question on every save. Sign in redirects only to local addresses. Search, verification and all scripts escape what visitors type (no `innerHTML`, `Html.Raw` or raw SQL). Logo uploads are checked by content, not only by name. Swagger UI and the OpenAPI document need an administrator with two step sign in. Caddy replaces forwarded headers instead of passing on the visitor's, and the backend trusts only Caddy. No known vulnerable packages in .NET or npm.

| Finding | Severity | Fix |
| --- | --- | --- |
| TRACE, PUT, PATCH, DELETE or an invented method on a page rendered it without running its code, so signed in pages answered 500 (with a stack trace in Development) | Medium | Pages answer 405 with `Allow: GET, HEAD, POST`. The API and SignalR keep their own handling |
| The live monitor hub accepted a WebSocket from any page on the same site, such as another subdomain. Hub calls (force submit, warn, extend time) carry no anti forgery token | Medium | Hub requests with an `Origin` other than the portal's own address are refused with 403 |
| Cookies were marked Secure only when the backend saw HTTPS, so a proxy that dropped `X-Forwarded-Proto` would let them travel over HTTP | Low | Outside Development every cookie is always Secure |
| `X-Frame-Options` only on some pages, no cross origin isolation, HSTS for 30 days | Low | `X-Frame-Options: DENY`, `Cross-Origin-Opener-Policy` and `Cross-Origin-Resource-Policy: same-origin`, `frame-src 'none'`, HSTS for a year with subdomains |
| Cookie names (`.AspNetCore.Identity.Application` and others) and Caddy's `Server` header name the software | Informational | Cookies are `auca.session`, `auca.csrf`, `auca.notice` and `auca.signin-step`; Caddy drops `Server`. Everyone signs in again once after the update |

New API tests cover each fix: methods refused on four kinds of address, hub connections from five origins, and the headers and cookie flags.

**Second round, as an attacker.** Business logic, races, revoked accounts and background jobs:

| Finding | Severity | Fix |
| --- | --- | --- |
| One malformed queued email (for example an exam title with a line break, which the server accepts) threw away the whole sending round before it was saved. Emails already sent in that round went to the same students again every 30 seconds, forever, and nothing after the bad one was ever sent | Medium | Each email's outcome is saved at once and any failure stays with that email. Line breaks in subjects become spaces, so a title can never add mail headers |
| A live monitor connection kept the sign in it opened with. An invigilator deactivated or moved to another role during an exam could still force submit, warn and watch students until the browser closed | Medium | Every hub call checks the account's security stamp in the database and closes the connection if it changed |
| The change password form had no limit, so someone using a session left open on a lab computer could guess the real password and keep access after that session ended | Low | 5 attempts per 15 minutes per person |
| A student could create transcripts without limit, each adding rows and an audit entry | Low | 5 an hour per student |
| Two clicks on Start exam at the same moment made the second request fail with a server error | Low | The losing request resumes the attempt the other one created |

| One person could hold any number of live monitor connections, each using server memory | Low | 10 open at once and 20 new ones a minute per person; the 11th is closed with a reason |
| Nothing dropped clients that open connections and send bytes very slowly | Low | The bundled Caddy closes connections that take over 10 seconds to send headers or 60 seconds to send a body, and idle ones after 2 minutes |
| Only chosen actions had a rate limit. Every other page and API call had none, so a script or scanner could call them as fast as the server answered | Medium | A ceiling on everything else: 300 requests a minute per signed in person, and 1200 a minute per address before sign in (the campus shares one address). Both are settings. Refusals carry `Retry-After`, the API answers `rate.limited` and pages explain what to do. Handing in an exam, the error page and live monitor calls are exempt |

**Every limit now in place:**

| What | Limit | Counted per |
| --- | --- | --- |
| Failed sign ins | 50 in 15 minutes (2000 on campus), 5 per account in 10 minutes, account lock after 20 | Address, and account with address |
| Answer saves | 40 in 10 seconds | Person |
| Integrity flags | 20 in 10 seconds, at most a fixed number per attempt | Person |
| Viewing or downloading transcripts | 10 a minute | Person |
| New transcripts | 5 an hour | Person |
| Changing password | 5 in 15 minutes | Person |
| Search | 30 a minute | Person |
| Public transcript verification | 20 a minute | Address |
| Live monitor connections | 10 open, 20 new a minute | Person |
| Everything else | 300 a minute signed in, 1200 a minute before sign in | Person, or address |
| Request size | 2 MB (Kestrel and Caddy) | Request |

Rate limits slow a script or a single machine down; they cannot stop a flood from thousands of machines. That needs protection in front of the server, such as the university's firewall or a service like Cloudflare.

Tests prove each one; the email and live connection tests were run without the fix first and failed. Checked and found sound: paging cannot overflow, extra time is capped at 240 minutes per student, appeals are one open at a time within the window, administrators cannot change or deactivate themselves, exams lock once their session starts, and two step sign in cannot be bypassed or brute forced.

**Known limits, by design:** the exam room's tab switch and copy checks run in the student's browser, so a student who changes the page in developer tools can silence them. They are evidence for the invigilator, not a lock; the server never trusts the browser for time, answers or marks. Testers should also be told that LocalDB could not be started for this review, so the live probes ran through the in-process test host on SQLite rather than against SQL Server.

## Audit trail and roles (follow up)

A second review asked whether every action can be traced. It found the audit log recorded 40 kinds of data change, but missed sign ins, network addresses, some old values and protection against edits in the database. All of it was fixed in the commit after `b71ebcb`:

| Gap | Fix |
| --- | --- |
| Sign ins not recorded | Successful and failed sign ins, sign outs, password changes and two step sign in being turned on are audit entries |
| No network address | Every entry stores the address and the request id that matches the server log. The audit log page shows and searches the address |
| Missing old values | Essay marks (old and new), user edits (each changed field), appeal decisions (the corrected mark), total extra time |
| Audit log could be edited in the database | A background job seals each new entry into a hash chain within seconds. Record check verifies it and reports a changed, deleted or unsealed entry. Tests change, delete and unseal entries and see each one reported |
| Account changes saved apart from their entry | Creating, editing, role changes, password resets and deactivation are saved in one transaction with their entry |
| Looking was not recorded | Opening a student's record, a student's answers or a conduct report adds an entry |
| Only administrators could read the log | The page moved to the exam office (administrators keep it), so someone other than an administrator reviews administrators |

Roles were already well enforced: page rules per role, ownership checks again in the services, no self approval, no self role change, changes reach open sessions within a minute. One gap was found and fixed: creating an account did not check the administrator role inside the service (the page did).

A password reset now also resets two step sign in, so an administrator can help someone who lost their phone. The reset, and the new password the person must then choose, are both in the audit log.

## Findings

### H1. Behind Next.js the backend cannot tell visitors apart, and a visitor can claim any address

**Where:** [next.config.ts](../../frontend/next.config.ts) rewrites, `UseForwardedHeaders` in [Program.cs](../src/AucaExamPortal.Web/Program.cs), every use of `RemoteIpAddress`

Next.js forwards requests to the backend from `127.0.0.1` and does not add the visitor's address. Tested:

| Visitor sends | Backend receives |
| --- | --- |
| Nothing special | Connection from `127.0.0.1`, no `X-Forwarded-For` |
| `X-Forwarded-For: 203.0.113.66` | The same header, unchanged |

The backend trusts `X-Forwarded-For` from local addresses by default, so it uses whatever the visitor wrote. Effects:

* **Everyone shares one sign in limit.** 50 wrong passwords from anyone in 15 minutes block sign in for the whole portal, on both the Next.js and the Razor sign in pages.
* **The limits can be skipped.** A script that changes the header on each try is never limited, on sign in or on Verify.
* **Anyone can block a chosen network.** Sending 50 wrong passwords with the campus address in the header blocks sign in for everyone on campus.
* **The allowed network check in the exam room is wrong.** Every student appears to connect from `127.0.0.1`, so with "Require campus network" on, every student is flagged. A student at home can also send the campus address and not be flagged.
* **The address stored when an attempt starts is wrong** for every student.

**Fix:** in production, put an HTTPS proxy (IIS, nginx or Caddy) in front of Next.js that **replaces** `X-Forwarded-For` with the real address, and never expose Next.js or the backend directly. Document it in deployment.md as a requirement, not an option. For local runs, accept the limitation, but do not demo the network check through Next.js.

### H2. Sign in redirects and transcript QR codes point at the backend's internal address

**Where:** cookie sign in redirect, [Transcripts.cshtml.cs:40](../src/AucaExamPortal.Web/Pages/Student/Transcripts.cshtml.cs)

Next.js changes the `Host` header to the backend's own address (`changeOrigin`) and passes redirects through unchanged. Tested: opening `/Admin/Users` through the frontend while signed out returns `Location: http://127.0.0.1:5000/Account/Login?ReturnUrl=...`. The browser leaves the frontend:

* On a laptop it silently lands on the backend directly, outside the frontend's Content Security Policy.
* In production, with the backend on a private address, the page does not load at all.

Transcript PDFs build their verification link the same way, so a transcript downloaded through the frontend prints a QR code and link to `127.0.0.1`. An employer scanning one gets nothing. Transcripts downloaded that way need downloading again after the fix.

**Fix:** Next.js already sends the public host in `X-Forwarded-Host` and overwrites any value the visitor sends (tested). Add `ForwardedHeaders.XForwardedHost` in the backend, set `AllowedHosts` to the real domain (see L4), and preferably take the verification link's base address from a `Portal:PublicUrl` setting rather than from the request.

### H3. Administrators hold every staff role (unchanged)

**Where:** [Roles.cs:16](../src/AucaExamPortal.Domain/Users/Roles.cs), [CourseService.cs](../src/AucaExamPortal.Application/Academic/CourseService.cs) `CanTeachAsync`

An administrator is also exam officer, lecturer, moderator and invigilator. One account can write questions, grade, decide appeals with a new mark, publish results and monitor any exam. Everything is logged and the results chain stays intact. The team's position, recorded in [security-assessment.md](security-assessment.md), is that this is intended. If so, the documentation must say so (see L6): the README demo answers "Can an administrator change a mark?" with "No", and a reviewer will test that first.

**Fix:** either remove Lecturer and Exam officer from `GrantedToAdministrators`, or correct the documentation.

### M1. Anyone can lock a student out right before an exam (unchanged)

Student emails follow a public pattern. Five wrong passwords lock the account for 10 minutes, on both sign in pages. Because of H1, the per address limit no longer slows this down.

**Fix:** let the invigilator unlock a student from the monitor, and lock by account and address together once H1 is fixed.

### M2. Temporary and first passwords never have to be changed (partly fixed)

`docker-compose.yml` no longer ships a known administrator password. Fixed. But after an administrator resets a password, or after the first administrator is created, the person is still never asked to change it.

**Fix:** a "must change password" flag set on reset and on bootstrap, checked after sign in.

### L1. Data protection keys are lost on restart unless configured (partly fixed)

`DataProtection__KeysPath` now exists and is documented. It is not set in `docker-compose.yml`, so a rebuilt container still signs everyone out and breaks open exam forms until the student signs in again.

**Fix:** mount a volume and set `DataProtection__KeysPath` in the compose file.

### L2. Locked and deactivated accounts reveal that the email exists

Unknown and real emails get the same message, but after five wrong passwords a real account says "locked" and a deactivated one says "deactivated". Common practice, but it confirms which addresses are real.

**Fix:** accept it, or show the general message and explain lockout in the help text.

### L3. The API sign in does not log refusals

The Razor sign in logs a warning when an address or account is blocked. The new `/api/v1/auth/login` logs nothing, so attacks through the new frontend leave no trace in the log.

**Fix:** log the same two warnings in `IdentityEndpoints.LoginAsync`.

### L4. Any host name is accepted (unchanged)

`AllowedHosts` is `*`. It matters more once H2 is fixed, because the host name then comes from a header.

**Fix:** set the real domain in production.

### L5. Setup and deployment details

* "Keep me signed in" is on both sign in pages and lasts 8 hours on shared lab computers.
* The Docker database login is `sa`.
* The frontend sends every request, sign in passwords included, to `http://127.0.0.1:5000` unless `PORTAL_API_ORIGIN` was set before `npm run build`. On this computer port 5000 belongs to another application.
* Next.js script files are served without `X-Content-Type-Options`, because `proxy.ts` only covers `/portal`.

### L6. Documentation that does not match the code

* README demo Q&A: "Can an administrator change a mark? No." Today the answer is yes, through grading or an appeal, and it is logged (H3).
* [architecture.md](architecture.md) says flags are seen by "the session's invigilators and the exam office". Administrators see them too.

### I1. Exam room protections run in the browser

Blocking copy, paste and developer tools can be bypassed. The docs say so and treat flags as signals for a person to judge. No change needed.

## Withdrawn from the last audit

**"A student can send fake flags to another exam's invigilator" was wrong.** `IntegrityService.RecordEventAsync` already refused a session that does not match the student's own attempt, and the live notification is sent only after that check passes. A regression test now proves it. The related point, that there was no limit on flag reports, was real and is fixed.

## Fixed since the last audit

* Flag reports are limited to 20 per 10 seconds per student, without slowing answer saves or submission.
* Backend responses send `Permissions-Policy` and no longer send `Server: Kestrel`.
* The compose file no longer contains a first administrator password.
* Data protection keys can be stored persistently (see L1 for what is left).
* The phone account menu has an accessible name, and the audit log table can be reached with the keyboard.
* Adding two courses with the same code at the same moment gives a clear message instead of a server error, and very large page numbers return an empty page instead of the first one.

## What passed

* API: anonymous calls get 401 and other roles get 403, never a redirect. Unknown API paths return a 404 problem, not HTML. The OpenAPI document is administrators only.
* CSRF: sign in, sign out and course creation without a token, or with another browser's token, are refused and change nothing. No CORS headers are sent, so other sites cannot read the token.
* Input: field lengths match the database, the password is capped at 4096 characters, and invalid fields come back as field errors with instructions.
* Frontend: strict Content Security Policy with a fresh nonce per request, no inline scripts, `frame-ancestors 'none'`, no `X-Powered-By`, no source maps. The sign in page only returns to a path on the same site, so `returnUrl` cannot send users elsewhere. Admin pages are hidden for other roles, and the API refuses them anyway.
* Packages: no known vulnerabilities in NuGet or npm.

## UX and accessibility

| # | Severity | Issue | Where | Fix |
| --- | --- | --- | --- | --- |
| U1 | Serious | Through the frontend, opening any older page while signed out sends the browser to the backend's address (H2) | Next.js rewrites | Fix H2 |
| U2 | Moderate | The course filter only searches the page currently shown, so a course on page 2 looks missing | [courses/page.tsx](../../frontend/app/portal/admin/courses/page.tsx) | Search on the server, or say "on this page" in the label |
| U3 | Moderate | The admin menu mixes new and old pages, so most links reload the whole screen with a slightly different header | [navigation.tsx](../../frontend/components/navigation.tsx) | Expected during the migration; keep the header identical |
| U4 | Moderate | The exam room has no `main` landmark (unchanged) | [Attempt.cshtml](../src/AucaExamPortal.Web/Pages/Student/Attempt.cshtml) | Wrap the paper in `<main>` |
| U5 | Moderate | Before the first answer, the exam header says "Not saved yet", which reads like an error (unchanged) | [Attempt.cshtml:82](../src/AucaExamPortal.Web/Pages/Student/Attempt.cshtml) | "No answers yet" |
| U6 | Minor | The demo practice test calls its first part "Short answers" but starts with multiple choice (unchanged) | [DemoActivitySeeder.cs:268](../src/AucaExamPortal.Infrastructure/Seeding/DemoActivitySeeder.cs) | Rename the part |

Radio and checkbox size on phones (18 px) was not rechecked this time.

## What scanners will probably report

* **OWASP ZAP through the frontend:** redirects to another host (H2) and missing `X-Content-Type-Options` on `/_next` files (L5).
* **Code scanners such as CodeQL:** client addresses taken from a forwarded header (H1).
* **A manual tester:** H1 and H2 within minutes, by sending `X-Forwarded-For` and by opening any old page while signed out.

## Source review and regression checks, 7 December 2026

Reviewed exam attempts, grading, results, appeals, Identity, SignalR, Razor Pages, the Next.js sign in flow and the deployment settings. The changes below follow the portal's single server deployment model.

| Area | Finding | Change |
| --- | --- | --- |
| Exam attempts | A save and a submission could race, leaving a saved answer out of the grading snapshot. Starting another exam could also leave unrelated changes pending in the database context when the new paper was unavailable. | Serialize writes for each student and load answers for expiry only after taking the lock. Save the submission, grading snapshot and audit entry together. End another attempt only when the new one can open. |
| Results and appeals | Duplicate requests could race to publish results or act on the same appeal. An attempt interrupted by opening another exam could still be resumable when results were published. | Serialize publication and appeal writes. Wait for outstanding attempts to reach submission before treating the exam as over. |
| Sign in | The return URL lost its origin during normalization. Recovery codes were modified before validation, and password resets kept the old recovery codes. | Keep the validated origin in the redirect. Pass recovery codes to Identity with their original format, clear them on a password reset and require a verified second step to replace them. |
| Live monitoring | The origin check skipped the URL scheme, and passive connections could stay open after account revocation. | Match the full origin. Close connections on authentication expiry and check the security stamp every 30 seconds, including when the client sends no messages. |
| Private responses | Authenticated pages without a form could be cached. Invalid exam request bodies could reach application logic. | Send private responses and transcript verification responses with no store. Reject invalid exam request bodies at the page boundary. Apply HSTS after trusted proxy headers are read. |
| Exam room | The countdown discarded unsaved work before the server issued a receipt, even if an invigilator added time. | Keep the draft until submission is confirmed and reopen the room if extra time arrives after the countdown. |

The Release build passed with zero warnings. All 296 unit tests, 70 API tests and 3 exam room tests passed. The frontend type check and production build passed. NuGet and npm scans reported no known vulnerabilities. A fresh SQL Server LocalDB instance applied the migrations and served branding, sign in and transcript verification over local HTTPS. The protected courses endpoint refused an anonymous request.

Production HTTPS routing, email delivery, recovery procedures and full exam capacity still need staging evidence. The checks below extend this review.

## Result checkpoint and full exam load, 7 December 2026

Each new mark updates a separate checkpoint row with the expected count and last hash. The checkpoint and mark commit together. Verification checks the links between marks and compares the surviving records to the checkpoint. If the last mark disappears, the exam office sees a checkpoint error and published transcripts can no longer verify as genuine. Publication and issuance of new transcripts stop until the records are checked. A missing last mark also prevents new marks from being appended to the shortened chain.

The migration uses the existing chain as its starting point. It cannot find a deletion that happened before the migration. Because the checkpoint lives in the same database, a coordinated alteration of the records and checkpoint, or a rollback of the whole database, still requires independently retained evidence.

The full exam run used real HTTPS requests and SignalR connections over loopback, a disposable SQL Server LocalDB instance, and 50 synthetic students. It included 20 questions per student, 50 simultaneous connections, 20 rounds of concurrent saves, five reloads, 45 manual submissions and five submissions by the expiry worker. The clock was advanced after the manual submissions to exercise the worker without waiting out the scheduled hour. Staff then marked 50 essays, recorded 50 totals and published them. Every student could see their mark and one issued transcript verified publicly.

| Check | Observed result |
| --- | --- |
| Answers and receipts | 1,000 saved answers, 50 matching receipts and 50 correct totals |
| Live monitor | 50 join events and 50 submission events |
| Local HTTP run | 1,513 requests, zero unexpected responses |
| 95th percentile in the final run | Open attempt 546 ms, save answer 101 ms, submit 400 ms |
| Result migration | Backfilled a preexisting mark, then matched all 51 marks after the exam |
| SQL demo import | Checkpoint matched all 28 demo marks and a second import preserved the count |
| Backup and restore | SQL Server verified the backup checksum and checked the restored database. The checkpoint, 51 result rows and 1,000 answers matched after restore. |

These timings measure one local server with a small database and a compressed exam sitting. They do not establish production capacity, browser accessibility, external email delivery or behaviour behind the production proxy.

## External checkpoint and restore test, 7 December 2026

The portal now appends each checkpoint to a persistent file outside SQL Server and flushes it to disk before committing the corresponding mark. The database keeps a mirror for its own consistency check. Verification compares both checkpoints with the result chain. A mismatch blocks new marks, publication and new transcripts. An interrupted commit may leave the file ahead of the database and also requires investigation.

In the restore test, a SQL backup with one mark was restored after the portal recorded a second mark. The restored chain and its database checkpoint agreed. The external file still showed two marks, so the exam office page displayed the warning. A production mode restart against the restored database logged the mismatch and preserved the newer file. The result tests also cover a missing file, an incomplete file record and a failed file write.

After the restore test, the full local HTTPS workload passed again on the current database. It exercised 50 concurrent students over 20 questions, with 1,000 saved answers, 45 manual submissions, five automatic submissions, 50 correct published totals and successful transcript verification. All 1,513 HTTP requests returned the expected responses. The 95th percentile was 76 ms for answer saves and 384 ms for manual submissions. The exam clock was advanced to reach the deadline during the run.

Detection relies on preserving the latest external file. Restoring both the database and the checkpoint to an older version would remove the evidence of a rollback.

## Browser inspection, 7 December 2026

Inspected the Next.js sign in and course pages, the retained navigation, and a practice exam in Edge using an isolated LocalDB database. The 360 pixel viewport exposed a false integrity warning caused by the window size check. Removed the shortcut and window size checks and relabeled historical events as unverified. New flags for that signal are refused.

The exam credential was present in the rendered HTML. It now stays in an HttpOnly cookie. The page sends an identifier tied to the session that rendered it, so a tab left open before a resume cannot use the new cookie. Verified this with two tabs, then saved and submitted from the current tab and received a receipt.

The mobile menus in both interfaces allowed keyboard users to reach controls behind the overlay. Verified that focus now stays in the open menu and returns to its button on Escape. Exam controls now identify their question prompt and display the same answer length limit enforced by the server. The course form exposes its required fields before submission.

The browser also requested the conventional favicon URL, which returned 404. That URL now leads to the portal icon. The 50 student local HTTPS workload passed after the credential change. All 1,000 answers, 50 receipts, 50 marks and 50 live join events were verified. All 1,513 HTTP requests returned their expected responses.
