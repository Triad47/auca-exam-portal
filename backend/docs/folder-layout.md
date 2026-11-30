# Folder Layout and Browser Inspection

Updated on 30 November 2026. The project root is `C:\Users\abc\Desktop\auca-exam-portal`.

## Current folders

| Folder | Contents |
| :--- | :--- |
| `backend/src/AucaExamPortal.Web` | ASP.NET Core API, Identity endpoints, SignalR, retained Razor screens and design assets |
| `backend/src/AucaExamPortal.Application` | Business operations, DTOs and application interfaces |
| `backend/src/AucaExamPortal.Domain` | Entities and authoritative examination rules |
| `backend/src/AucaExamPortal.Infrastructure` | Database, migrations, Identity and integrations |
| `backend/tests` | xUnit service tests and HTTP integration tests |
| `backend/tests/security` | Scripts that exercise both processes through HTTP or WebSocket connections |
| `backend/docs`, `backend/database` | Documentation and the SQL script with demo data |
| `frontend` | Next.js, TypeScript, React components and browser API contracts |

The repository root holds no files, only `backend`, `frontend`, `.github` (README, CONTRIBUTING and CI, which GitHub reads from there) and `.vscode` (F5 and tasks). The .NET solution, SDK selection, shared package and build configuration, Docker files and the AI tool instructions (`AGENTS.md`) live in `backend`. The frontend and backend have separate source folders and separate running processes. The frontend does not contain database access or password verification code.

Razor screens are still part of the backend host during migration. Moving folders does not make those workflows Next.js screens. They remain available until their complete replacements pass the preservation checks in API Migration Plan. Shared CSS and fonts continue to come from the existing design system.

## Paths changed

| Original location | Current location |
| :--- | :--- |
| `src/AucaExamPortal.Client` | `frontend` |
| `src/AucaExamPortal.Web` | `backend/src/AucaExamPortal.Web` |
| `src/AucaExamPortal.Application` | `backend/src/AucaExamPortal.Application` |
| `src/AucaExamPortal.Domain` | `backend/src/AucaExamPortal.Domain` |
| `src/AucaExamPortal.Infrastructure` | `backend/src/AucaExamPortal.Infrastructure` |
| `tests/AucaExamPortal.UnitTests` | `backend/tests/AucaExamPortal.UnitTests` |
| `tests/AucaExamPortal.ApiTests` | `backend/tests/AucaExamPortal.ApiTests` |
| `tests/security` | `backend/tests/security` |
| `docs`, `database` | `backend/docs`, `backend/database` |
| `AucaExamPortal.sln`, `Directory.*.props`, `global.json`, `.editorconfig`, `.config`, `Dockerfile`, `docker-compose.yml`, `AGENTS.md`, `PRODUCT.md` | `backend` |
| `README.md`, `CONTRIBUTING.md` | `.github` |

Earlier handbook source paths and assessment logs describe the checkout when they were collected. Use this mapping when locating their source files. Historical evidence was not rewritten to imply it was collected after this move.

The solution paths, Docker copy and publish paths, CI client working directory and npm cache path, editor tasks, editor launch settings and current setup instructions have been updated. Project names, namespaces, user secrets identifiers, database entities and migrations were preserved. Docker execution was unavailable, so its revised paths were checked rather than built in a container.

## Running the two processes

From the `backend` folder, start the backend for local development:

```powershell
dotnet run --project src/AucaExamPortal.Web --no-launch-profile -- --urls http://127.0.0.1:5000 --environment Development
```

In another terminal:

```powershell
Set-Location C:\Users\abc\Desktop\auca-exam-portal\frontend
npm ci
$env:PORTAL_API_ORIGIN = 'http://127.0.0.1:5000'
npm run dev
```

Open `http://127.0.0.1:3000/portal/sign-in`. For production builds, set the intended backend origin before `npm run build`. The origin is included in the built rewrite configuration. Loopback HTTP is for local use; production still requires the trusted HTTPS edge described in API Migration Plan.

When moving a deployed host's physical content root, preserve its Data Protection keys and existing application discriminator. Default discriminator values can depend on the content root. This local source reorganization does not move production keys or modify a production deployment.

## Browser inspection results

The browser checks used a production Next.js build, an ASP.NET Core Production host and the separate SQL database `auca_security_load_20261130`. No checks connected to the original portal database.

Sign in, course listing and course creation validation were exercised through the browser. The captured browser diagnostic output contained zero console errors and zero warnings for those flows. Empty course input produced the intended field messages and moved focus to the department field. Rendered logo images loaded, and no inline event handler attributes were present in the inspected form.

Sixteen separately checked requests for the sign in page's scripts, styles, icons, images and referenced font files returned 200. The production Content Security Policy did not permit unsafe inline scripts or unsafe evaluation. The recorded checks in the Obsidian vault distinguish the browser observations from these HTTP asset checks.

After the folder move, the Release backend build had zero warnings and zero errors. All 291 backend tests passed, including the HTTP factory tests with the new project paths. The Next.js production build passed. The existing API and UI code was moved with its project folders rather than reimplemented.

These observations apply to the exercised flows. A clean console is not evidence that every page, device, browser or failure condition is flawless. The previous penetration and load findings and remaining limits are in Security Assessment.

## What Inspect Element can reveal

Anyone can inspect the rendered HTML, CSS, browser JavaScript and API requests. Minified production code is still readable. Next.js production browser source maps are disabled by default in the installed version, but that does not make the frontend secret.

Inspecting or editing a page must not grant a role, change an official score, extend an examination deadline or bypass ownership checks. Those decisions remain on the server. The existing security tests verify the assessed authentication, role, antiforgery and SignalR rejection boundaries.

The Network panel can correctly show 400 or 422 for invalid input, 401 for an absent session, 403 for denied access, and 429 for throttling. Those responses are part of the security contract and must not be hidden or changed to success responses to make the panel appear empty. The UI must handle them with useful messages.

Opening developer tools inside a live examination can also produce the existing integrity signal. That remains a flag for human review and never automatically changes a mark or penalizes a student. This assessment did not disable examination integrity reporting to make browser inspection look quiet.

Related notes: Migration Progress, Security Assessment, Load Test Results, Migration Acceptance Checklist.
