# AUCA Exam Portal readiness review

**Reviewed:** 3 December 2026
**Scope:** Current `main` worktree, backend Razor/API/SignalR, Next.js migration slice, deployment files, tests and product guidance.
**Decision:** **Code fixes prepared; live deployment not yet cleared.** The application defects below have been corrected in this worktree. Production routing, SMTP delivery, exam-scale capacity, recovery and accessibility still need verification on the Linux staging environment. This is a source and configuration review, not a fresh penetration test or a live user study.

## What was verified in this review

| Check | Result | Meaning |
| --- | --- | --- |
| Git worktree | Clean at review start | Findings refer to the checked-out source. |
| `dotnet build --configuration Release --no-restore` | **Passed:** 0 warnings, 0 errors | Dependencies were restored before this follow-up run. |
| `dotnet test --configuration Release --no-build --no-restore` | **Passed after fixes:** 293 unit tests and 55 API tests, 0 failed or skipped | Includes course search, pending-email and Swagger authorization regression tests. |
| `npm run typecheck` | **Passed** | TypeScript check after `npm ci`. |
| `npm run build` with `PORTAL_API_ORIGIN=http://127.0.0.1:5100` | **Passed** | Production frontend build; the origin was a build-time placeholder for local verification, not a deployed backend. |
| `node --check` on `exam-room.js` | Passed | Syntax only; it does not exercise autosave or submission. |
| `node --test backend/tests/browser/exam-room.test.mjs` | **Passed:** 2 tests | Simulates a failed answer save, refused submission, successful retry and deadline expiry during a stalled save. It is not a full browser exam. |
| `npm audit --omit=dev --audit-level=high --offline` | **Passed:** 0 vulnerabilities in the local audit cache | Repeat online in CI; offline data may be stale. |
| Python compile of local security scripts | Passed | Syntax only; the HTTP probes were not run. |
| Prior assessment | [`backend/docs/security-assessment.md`](backend/docs/security-assessment.md) records focused ZAP/probe checks and a 50-user read load run from 30 November | Historical, scoped evidence. It does not establish capacity for a real exam sitting. |

The current review did not run the app in a real browser, test a production HTTPS edge, restore a backup, or conduct assistive technology testing. Those areas are marked **unverified** below rather than passed. Docker is unavailable here. An initial restore/build attempt was blocked by sandbox network access; after dependencies became available, the no-restore build and tests above passed.

## Findings and remediation status

### P0. Submission could proceed with unsaved answers (fixed in worktree)

**Area:** Exam correctness, reliability, student UX
**Evidence:** [`exam-room.js`](backend/src/AucaExamPortal.Web/wwwroot/js/exam/exam-room.js), `flushSaves`, `performSave` and `submitExam`.

The original `flushSaves()` waited only for requests currently in flight. A failed save could remain queued for retry while `submitExam()` sent the final submission. It now freezes answer inputs, flushes pending edits, waits for follow-on saves, and refuses submission unless the pending set is empty. Inputs become editable again if submission fails. The new Node regression test covers a failed save followed by a successful retry.

**Still required:** Reproduce the sequence in a real browser against a staging backend, including multiple in-flight answers and deadline expiry. Verify the stored answers, receipt and grade match what the student saw.

### P1. Unconfigured email was recorded as delivered (fixed in worktree)

**Area:** Production readiness, notifications
**Evidence:** [`EmailOutboxWorker.cs`](backend/src/AucaExamPortal.Infrastructure/Email/EmailOutboxWorker.cs) and the empty default host in [`appsettings.json`](backend/src/AucaExamPortal.Web/appsettings.json).

The worker now leaves messages pending and logs a warning when SMTP is absent. A unit test checks that a queued message is not marked sent. The production Compose template requires an SMTP host.

**Still required:** Send a real staging notification, verify delivery and monitor failed or aging outbox messages.

### P1. Local Compose needed safer defaults (fixed in worktree)

**Area:** Security, deployment
**Evidence:** [`backend/docker-compose.yml`](backend/docker-compose.yml) and [`backend/docs/deployment.md`](backend/docs/deployment.md).

The local Compose file now requires a caller-supplied SQL password and binds SQL and HTTP to loopback. A separate [`deploy/compose.yml`](deploy/compose.yml) uses an external SQL Server connection, private app network, HTTPS edge, trusted proxy address and no published backend/frontend ports. The production template requires a restricted external SQL login with a valid TLS certificate.

**Still required:** Validate Compose and Caddy on the Linux staging host, supply real secrets outside Git, verify SQL certificate validation and restricted permissions, and pin reviewed image versions.

### P1. Exam-scale and recovery behavior are unproven

**Area:** Capacity, continuity, data recovery
**Evidence:** [`portal-load.js`](backend/tests/security/portal-load.js) reads course/session/presentation pages but does not save answers or submit exams; [`backend/docs/deployment.md`](backend/docs/deployment.md) calls for an off-host backup and a full-sitting load test. The prior assessment explicitly limits its 50-user result to a brief read workload.

**Required:** Test at the largest expected sitting with realistic question papers, concurrent autosaves, last-minute submission bursts, SignalR traffic, and a production-sized database. Measure failures and p95/p99 response time, SQL resource use, outbox lag and worker progress. Automate off-host backups and rehearse a restore with result-chain verification. Rehearse connection loss, process restart and database outage outside an exam window. Agree on recovery time and acceptable data loss before launch.

### P1. Production topology is packaged but not verified end to end

**Area:** Release operations, security
**Evidence:** [`frontend/Dockerfile`](frontend/Dockerfile), [`deploy/compose.yml`](deploy/compose.yml), [`deploy/Caddyfile`](deploy/Caddyfile) and [`deploy/README.md`](deploy/README.md) provide a Linux Docker starter. [`frontend/next.config.ts`](frontend/next.config.ts) embeds the internal backend origin at build time. No target-host deployment has been performed.

**Still required:** Run the stack on staging, verify the public HTTPS route for API, Razor, assets, SignalR, transcripts and sign in, then run the security probes. Pin images and exercise the rollback and key-preservation steps in the deployment guide.

### P2. Exam timer could stop after a submission error (fixed in worktree)

**Area:** Student UX, correctness cue
**Evidence:** [`exam-room.js`](backend/src/AucaExamPortal.Web/wwwroot/js/exam/exam-room.js), countdown and submission handlers.

The countdown now continues during submission. Deadline handling also runs while a save or submit request is pending, schedules a receipt reload, and prevents a new submit request after expiry. The Node regression tests cover a failed save and deadline expiry during a stalled save.

**Still required:** Check a slow request, network error and server rejection near the deadline in a real browser.

### P2. Course search was limited to the current page (fixed in worktree)

**Area:** Admin usability
**Evidence:** [`frontend/app/portal/admin/courses/page.tsx`](frontend/app/portal/admin/courses/page.tsx) now submits the search to the API. [`CourseService.cs`](backend/src/AucaExamPortal.Application/Academic/CourseService.cs) filters case-insensitively before paging; a unit test finds a course that was previously on a later page.

**Still required:** Check the search form and paging in a browser with a populated staging database.

### P2. Automated release gates still lack full browser workflows

**Area:** Test coverage, UX, maintainability
**Evidence:** [`.github/workflows/ci.yml`](.github/workflows/ci.yml) now runs the targeted exam-room Node regression and npm audit as well as .NET build/tests and frontend typecheck/build. There is still no full browser suite. [`backend/PRODUCT.md`](backend/PRODUCT.md) line 21 expects every role to work on a phone, while [`.github/CONTRIBUTING.md`](.github/CONTRIBUTING.md) line 194 only requires mobile student screens.

**Still required:** Add end-to-end browser coverage for sign in, each role's core flow, exam recovery/submission, grading/publication, appeals and transcript verification. Include keyboard, focus, contrast, screen-reader and phone-width checks. Resolve the mobile scope conflict with the product owner. A read-only staging smoke script is now in [`deploy/smoke.py`](deploy/smoke.py), but it has not run against a deployed host.

## Controls already present in source

- Authentication fallback policy and role-gated page folders are configured in [`Program.cs`](backend/src/AucaExamPortal.Web/Program.cs). The API uses antiforgery validation and sends 401/403 responses rather than login HTML.
- [`AccountGate.cs`](backend/src/AucaExamPortal.Web/Identity/AccountGate.cs) requires password change after an administrator-set password and two-step sign in for administrators and exam officers when enabled.
- The backend has request-size limits, selected rate limits, security headers, explicit trusted proxy configuration, audit records and a persistent Data Protection option. These need staging verification with the real edge and settings.
- The exam room has visible save status, retry, tab-local recovery, a review step before submission and server-side attempt ownership checks. The P0 finding is at the final submission boundary.
- The historical assessment was focused and documents its limits candidly; it should be used as a baseline for a fresh full-flow review.

## Release acceptance checklist

- [x] Fix the P0 save-then-submit path and cover the failed-save retry with a Node regression test.
- [ ] Verify stored answers, receipt and grading in a real browser against staging.
- [x] Keep emails pending when SMTP is absent and require an SMTP host in the production template.
- [ ] Prove a real staging email arrives and monitor outbox failures.
- [x] Run the Release backend build and tests, frontend typecheck and production build with restored dependencies (results above).
- [ ] Run dependency scans and the HTTP security probes against the intended staging deployment.
- [ ] Exercise all roles through the intended staging HTTPS topology, including cookie/session behavior, ownership denials, antiforgery and SignalR.
- [ ] Complete the full-sitting load, outage and restore rehearsals with recorded results and agreed pass thresholds.
- [ ] Test the exam room with keyboard, assistive technology, phone width and unreliable connection scenarios; resolve the staff-mobile requirement.
- [ ] Confirm grade policy and result-publication workflow with the exam office; obtain the feature owners' review of cross-feature contracts.
- [ ] Finalize the [deployment starter](deploy/README.md) with the operations owner: secrets, SQL permissions, backup ownership, monitoring thresholds and a rehearsed rollback.

**Verdict:** The identified application defects are fixed in this worktree, with targeted automated checks passing. The portal is **not yet cleared for real exams** until the Linux staging deployment, full sitting load, SMTP delivery, recovery rehearsal and core browser/UX checks have current evidence.
