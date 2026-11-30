# Frontend

This folder contains the Next.js application with strict TypeScript. The .NET application and its tests live separately in `backend`.

Start the backend using the instructions in [backend setup](../backend/README.md). From this folder:

```powershell
npm ci
$env:PORTAL_API_ORIGIN = 'http://127.0.0.1:5000'
npm run dev
```

Open `http://127.0.0.1:3000/portal/sign-in`. For a production build, set the intended backend origin before `npm run build`, then run `npm run start`. The origin is included in the built rewrite configuration.

The browser calls the API through the same public origin. Authentication and database credentials belong to the backend. The frontend does not contain a SQL connection or password verification logic. Styling and retained workflows are served by the backend through the migration routing configuration.

Inspect Element exposes the rendered HTML, CSS, JavaScript and browser API requests. Production browser source maps are disabled by Next.js's default configuration, but compiled JavaScript remains readable. Permissions, ownership, exam timing and grading must always be enforced by the server. A clean browser console is a useful check and does not prove that a system has no vulnerabilities.

Run `npm run typecheck` and `npm run build` before reviewing a change. Expected validation and access failures may appear as 400, 401, 403 or 422 responses in the Network panel. Do not convert those failures into successful responses to make diagnostics look empty.
