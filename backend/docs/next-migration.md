# Next.js and API migration

The first migration slice is implemented on the local `feature/next-api-migration` branch. It upgrades the backend to .NET 10 and EF Core 10, adds a protected API boundary, and introduces Next.js 16 with strict TypeScript. It does not replace the full portal yet.

## Folder layout

The repository root holds only `backend` and `frontend`, plus `.github` and `.vscode`. The four .NET projects are in `backend/src`, their test projects are in `backend/tests`, and Next.js is in `frontend`. Cross application HTTP assessment scripts remain in `tests/security`. The root solution, SDK configuration and shared .NET package settings remain at the repository root. Project namespaces and user secrets identifiers are unchanged.

The solution paths, CI, Docker copy paths, editor launch settings and current setup instructions use this structure. The original security evidence records the paths used when it was collected. Its results are historical evidence rather than current launch commands.

## Implemented boundary

| Area | Current implementation |
| --- | --- |
| Authentication | API login, current session, protected logout and antiforgery token issuance |
| Public branding | Institution name, short name and logo only |
| Authenticated presentation | Academic term and announcement, requiring sign in |
| Courses | Administrator API listing, department options, details and creation |
| Next.js screens | `/portal/sign-in`, `/portal/admin/courses`, `/portal/admin/courses/create` |
| Course details and membership | Existing Razor workflow, reached from the new course list |
| Other workflows | Existing Razor Pages, services and SignalR remain available |
| API documentation | `/swagger` UI and `/api/openapi/v1.json`, both requiring Administrator access |

The original Domain and Application business logic, database entities, migrations, result hash calculation, transcript references, grading and examination workers are unchanged. A test compares the current SQL Server model with the existing migration snapshot and verifies that no schema migration is pending.

The CSS, fonts, logo and icon definitions come from the existing design. The new course table uses the same mobile stacking classes and labels as the original responsive table script. Sidebar behaviour and user menu interactions are implemented with React lifecycles and cleanup.

## Local development

Use the .NET 10 SDK and Node.js 24. Restore the .NET tools and npm dependencies from the `backend` folder:

```powershell
dotnet tool restore
dotnet restore
Set-Location ../frontend
npm ci
```

Run the backend in one terminal. This example uses a separate demonstration database so the existing portal database is not used for migration checks:

```powershell
dotnet run --project src/AucaExamPortal.Web --no-launch-profile -- --urls http://127.0.0.1:52873 --environment Development --ConnectionStrings:Default 'Server=(localdb)\MSSQLLocalDB;Database=auca_next_migration_preview;Trusted_Connection=True;TrustServerCertificate=True'
```

Run Next.js in a second terminal:

```powershell
Set-Location ../frontend
$env:PORTAL_API_ORIGIN = 'http://127.0.0.1:52873'
npm run dev
```

Open `http://127.0.0.1:3000/portal/sign-in?returnUrl=%2Fportal%2Fadmin%2Fcourses`. The Development database contains the documented demonstration accounts. The loopback HTTP setup is for local verification only. Production requires HTTPS at the trusted edge.

`PORTAL_API_ORIGIN` has no default; Next.js refuses to start or build without it, because a guessed port can belong to another program that would then receive passwords. It must be a server configured HTTP origin without credentials or a path. It is never taken from a browser supplied destination.

Set `PORTAL_BEHIND_PROXY=true` only when an HTTPS proxy in front of Next.js sets `X-Forwarded-For` and `X-Forwarded-Proto`. Without it, Next.js removes those headers so a visitor cannot choose the address the backend sees. Add the public host name to the backend's `ReverseProxy:AllowedHosts` so redirects and transcript links use it (Development already allows `localhost` and `127.0.0.1`).

Next.js rewrites API and asset requests to the backend in development. Unmigrated routes also fall back to the same backend. The login cookie works across the new and retained routes. No tokens are stored in localStorage and no CORS policy is needed for this same origin browser flow.

For a production frontend build, set the intended backend origin when running `npm run build`; rewrites are part of the built routing configuration. Changing only the runtime environment does not rebuild those rewrites. Start the built Node server with `npm run start`. A Linux Docker starter with frontend packaging and Caddy routing is in [deploy](../../deploy/README.md); it has not yet been validated on the target host.

## Production routing during coexistence

Use a trusted reverse proxy with one public HTTPS origin. Route `/portal/*`, `/_next/*` and `/portal-icons.svg` to Next.js. Route `/api/*`, `/hubs/*`, `/branding/*`, the existing static asset paths and retained Razor paths directly to ASP.NET Core. SignalR should retain a direct WebSocket capable backend route.

Only the trusted edge should be publicly reachable. It must discard untrusted incoming forwarding headers and supply the real scheme, host and client address. Configure `ReverseProxy:KnownProxies` or `ReverseProxy:KnownNetworks` for that actual edge. Do not expose either loopback development server directly as the public production service.

The backend continues to own Identity, SQL Server access, domain rules and the two background workers. Do not start another backend worker instance just because Next.js is a separate process. The Docker starter is not a record of a production deployment or route cutover.

## Authentication and errors

The API requires explicit authentication and role policies. Cookie challenges under `/api` return 401 or 403 rather than redirecting to HTML. Razor requests retain their original redirect behaviour.

Cookie mutations require the matching antiforgery cookie and `RequestVerificationToken` header. The browser client obtains a fresh token before each mutation, including login and logout. Tokens are not cached across an identity change. The public branding response deliberately excludes announcements, password rules and notification settings.

API responses disable caching and use Problem Details for failures, with an application code and trace identifier. Invalid course input uses field errors. The new endpoint delegates course creation to the existing Application service, including code normalization, duplicate detection, transaction handling and audit recording.

The Next.js pages use a unique CSP nonce for framework scripts and dynamic rendering. Production does not permit unsafe script evaluation or unrestricted inline scripts. Development adds the limited framework debugging permissions documented in `proxy.ts`.

## Data Protection continuity

`DataProtection:KeysPath` optionally configures persistent backend key storage. `DataProtection:ApplicationName` optionally pins the application discriminator. Leaving both unset preserves the framework's existing defaults.

Before replacing a production host, preserve its existing key ring and match its existing discriminator. Choosing a new empty folder or unrelated application name will invalidate existing cookies and antiforgery state. Provision and protect the mounted directory for the runtime user. This option does not automatically move the current key ring or change production infrastructure.

## Verification commands

```powershell
dotnet build --configuration Release
dotnet test --configuration Release --no-build
Set-Location ../frontend
npm run build
npm run typecheck
npm audit --omit=dev --audit-level=high
```

The API test project uses the real request pipeline and Identity cookie handling with a separate SQLite database. It verifies anonymous and wrong role requests, antiforgery failures, login and logout, staff claims, course validation, normalized creation and audit, unknown API routes, private branding boundaries and protected OpenAPI access. It never connects to the normal portal database.

Browser verification used a separate LocalDB demonstration database. It covered sign in, invalid form submission with focus recovery, valid course creation, normalization, list display and opening the retained course details with the same session. Phone and laptop layouts were checked. This is not a full accessibility audit or a concurrent examination load test.

## Remaining sequence

1. Continue administrative APIs and Next.js screens for course membership, academic structure, users and settings.
2. Migrate scheduling and accommodations with the existing clash and time rules.
3. Migrate question authoring, moderation, exam building and publication.
4. Migrate grading, results, appeals, transcripts and public verification.
5. Migrate home and search while retaining role scoped projections.
6. Add authoritative answer revision and duplicate command protections before migrating the examination room and monitor.
7. Verify disconnects, credential expiry, deadline completion, concurrent marking, result appends and staff action retries.
8. Rehearse deployment and rollback outside a live sitting before retiring any retained route.

Until those stages pass their release checks, the original workflows remain the active implementation for features outside this first slice. A successful client build is not permission to replace the examination room or declare the migration complete.

## Local security and load assessment

The focused local assessment and its fixes are recorded in [security assessment](security-assessment.md). It covers ZAP, k6, authentication and authorization probes, repeated course writes, integrity report throttling and SignalR rejection paths. The expanded backend suite has 291 passing tests. The Obsidian vault contains the complete evidence bundle and repeat instructions. Production deployment and live examination capacity remain separate release gates.
