# Security Assessment

Assessed on 30 November 2026. Branch: `feature/next-api-migration`. The assessment used the local working tree, including the migration changes. It did not test a deployed production service.

> [!important] What this establishes
> The focused local checks passed after the fixes below. This is evidence for the implemented migration slice and selected retained boundaries. It is not a complete audit of every portal feature or proof that the system cannot be compromised.

## Results

| Check | Observed result |
| :--- | :--- |
| OWASP ZAP 2.17.1 | Three focused active scans completed; no high, medium or low alerts remained in the scanned scope |
| Informational ZAP alerts | Two notices identifying a modern web application, with no corrective action required |
| Scripted HTTP probes | 61 passed, 0 failed |
| Duplicate write exercise | Twenty pairs of simultaneous course creation commands, exactly one creation and one 422 response per pair |
| Credential spray | Fifty rejected attempts for nonexistent accounts, then two 429 responses |
| Integrity report burst | Twenty invalid reports refused with 400, then the next report throttled with 429; answer save and submission still reached their own validation |
| SignalR | Twenty four checks passed across all six roles, including twelve refused session or attempt invocations |
| Backend regression suite | 291 passed, zero failed, zero skipped |
| Release build | Zero warnings and zero errors |
| Frontend | Production build and strict TypeScript checks passed |
| Dependencies | npm production audit and NuGet direct and transitive vulnerability scans reported no known vulnerabilities |
| Final load run | 38,668 HTTP requests with no HTTP failures, up to fifty concurrent virtual users |
| Read response time | 95th percentile 275.37 ms; 99th percentile 294.94 ms |

The load thresholds were less than one percent HTTP failures, more than ninety nine percent successful checks, read p95 below 500 ms and read p99 below 1000 ms. All passed. Load Test Results explains the workload and its limits.

## Test environment and isolation

The database was `auca_security_load_20261130` on SQL Server LocalDB. It was created specifically for this assessment using the existing development seeder, then the backend ran in Production mode for HTTP testing. The original `auca_exam_portal` database was not used. The fixture contains demonstration accounts and invented academic activity.

ASP.NET Core listened on `127.0.0.1:52874`, the built Next.js server on `127.0.0.1:3001`, and the ZAP daemon on `127.0.0.1:52875`. ZAP used a local API key and a separate local configuration directory. No production address, external student account or public service was scanned. The downloaded tools remained in the chat's work directory and were not added to the application. Their archive SHA256 digests matched the official GitHub release asset digests.

The host reports an Intel Core i7 13620H, ten cores, sixteen logical processors and about 15.7 GiB RAM. Runtime tooling was .NET SDK 10.0.401, Node.js 24.19.0 and Python 3.15.2. ZAP used a portable Java 21 runtime. k6 was version 2.4.0. Client, servers and test tools shared this machine.

## Scope

The HTTP probes exercised anonymous access, every non administrator role against administrator course operations, private presentation and OpenAPI access, missing and forged antiforgery tokens, a token copied from another browser, malformed JSON, unexpected content types, forged authentication cookies, distant page numbers, numeric injection strings, private branding fields, sign out and a retained student results page.

Additional requests attempted to assign Administrator privileges during student sign in and reused an anonymous antiforgery token after authentication. Both attempts failed to cross their security boundary. The credential spray used nonexistent accounts, so it did not deliberately lock out the demonstration users.

ZAP passively inspected twelve seeded requests. Eleven returned 200; the administrator's request to the Student results page returned the expected access denial redirect. Active scans targeted the course list query, the course details path and the Next.js sign in return URL. Enabled rules covered path traversal, reflected XSS, SQL injection, SQL Server time based injection, server code injection, OS command injection and template injection. All selected rule runs completed. Some rules had no applicable input on the details path and sent no payload there. This was a focused scan, with no claim of complete route discovery, full browser crawling or complete POST operation scanning.

Manual scripts tested course mutations and authentication separately. The SignalR script negotiated real WebSocket connections for each role and tried to join nonexistent sessions and attempts with a forged attempt token. It verified that no group overview or successful completion was returned. This tests rejection paths, not a full valid exam monitoring session.

## Changes made

Assessment Findings records each finding, the change and its evidence. In brief, course creation now handles a competing insert without a server error, course business failures return their intended JSON error, pagination avoids integer overflow, and login rejects excessive credential lengths before password verification.

Integrity reporting now has its own sliding limit of twenty requests per ten seconds for an authenticated user. This limit applies only to the retained integrity reporting handler. It does not throttle page reads, answer saving or exam submission. Signals remain evidence for human review and never automatically penalize a student.

The retained layouts use the existing locally served font files rather than redundant Google Fonts links. Backend responses now include Permissions Policy and omit the Kestrel Server header. The retained mobile account menu has an accessible name, and the audit table can receive keyboard focus. No design token, color, spacing, exam timer, score rule, result chain, database entity or migration was changed.

Compose no longer contains a published first administrator password. A new installation must supply `AUCA_BOOTSTRAP_PASSWORD`. Existing account passwords are not changed by this setting. The deployment guide explains this and the remaining host configuration requirements.

## Existing audit reconciliation

The existing `backend/docs/audit.md` was read and left untouched. Its claimed cross exam integrity flag injection was not accepted without checking the implementation. The current `IntegrityService.RecordEventAsync` rejects a request when its session differs from the owned attempt's session. A new regression test confirms that no flag is saved for a forged session. Because the page notifies the monitor only after this service succeeds, that particular bypass was not reproduced. The separate absence of a reporting throttle was confirmed and fixed.

The audit's role and password policy concerns remain relevant. Administrators intentionally receive all staff roles; changing that would remove existing capabilities. Account lockout can be abused to delay a known student, persistent sign in is available on shared computers, and administrative password resets do not require a change at next sign in. These are recorded policy risks, not findings that this limited ZAP scan disproved. They need explicit product decisions and complete workflow tests before changing the established behavior.

## Remaining release work

Production still needs a real permitted host list, trusted proxy configuration, HTTPS verification, persistent Data Protection keys with the existing application discriminator, and a restricted SQL account. The local Compose example still uses a development SQL administrator account. Container deployment was not executed because Docker was not available. Removing the bootstrap default does not rotate a password on an already existing database.

The assessment does not establish capacity for fifty simultaneous exam takers. It did not load answer saving, final submission bursts, result publication, essay grading, backups, failover or long running SignalR delivery. It used a small seeded database, one application instance and a brief controlled workload. It did not exhaust every injection form, stored XSS path, file upload, object ownership rule or authentication timing channel. No independent external penetration review was performed.

Before a live sitting, test those workflows against production sized fixtures, measure database and process resources, rehearse connection loss and restarts, and repeat the assessment behind the intended HTTPS edge. Keep the retained examination room active until its migration and preservation checks pass.

## Evidence and reproduction

Assessment Reproduction gives the commands and ordering. Sanitized evidence is stored with this note. Raw HTTP messages, authentication cookies, antiforgery tokens and answer content were excluded from the exported ZAP findings.


Tool behavior and setup references: [ZAP API](https://www.zaproxy.org/docs/api/), [ZAP scan rules](https://www.zaproxy.org/docs/desktop/addons/active-scan-rules/), [k6 thresholds](https://grafana.com/docs/k6/latest/using-k6/thresholds/) and [k6 installation](https://grafana.com/docs/k6/latest/set-up/install-k6/).

Related notes: Migration Progress, Migration Security Matrix, Migration Acceptance Checklist, Security.

The full evidence bundle and the linked detailed notes are in the Obsidian vault under `09 Security Assessment`. Repeatable scripts are in `backend/tests/security`.

## Subsequent folder verification

The projects were subsequently moved into separate `backend` and `frontend` directories. Both builds and all 291 backend tests passed after the move. The additional browser and asset checks are recorded in [folder layout and browser inspection](folder-layout.md).
