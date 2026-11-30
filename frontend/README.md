# Frontend

This folder contains the Next.js application with strict TypeScript. The .NET application and its tests live separately in `backend`.

**In VS Code:** run `npm ci` in this folder once. Then open **Run and Debug**, choose **Backend and frontend** and press F5. The backend starts on `https://localhost:5001` and `http://localhost:5002`, the frontend on `http://127.0.0.1:3000`, and the browser opens the sign in page. **Frontend (Next.js)** alone works when the backend is already running from F5.

**From a terminal:** start the backend (F5, or `dotnet run --project src/AucaExamPortal.Web` from the `backend` folder). Then, from this folder:

```powershell
npm ci
npm run dev
```

Open `http://127.0.0.1:3000/portal/sign-in`. `npm run dev` expects the backend on `http://127.0.0.1:5002`; if yours runs elsewhere, set `$env:PORTAL_API_ORIGIN` first. `npm run build` has no default and stops until `PORTAL_API_ORIGIN` is set, so a server build never sends passwords to a guessed address. The frontend talks to the backend over plain HTTP on port 5002; the backend does not redirect those calls to HTTPS, because in production HTTPS is handled by the proxy in front of the frontend.

In development the browser console shows "inline style" Content Security Policy messages from Next.js's own developer tools. A production build (`npm run build`, `npm run start`) has none. For a production build, set the intended backend origin before `npm run build`, then run `npm run start`. The origin is included in the built rewrite configuration.

The browser calls the API through the same public origin. Authentication and database credentials belong to the backend. The frontend does not contain a SQL connection or password verification logic. Styling and retained workflows are served by the backend through the migration routing configuration.

Inspect Element exposes the rendered HTML, CSS, JavaScript and browser API requests. Production browser source maps are disabled by Next.js's default configuration, but compiled JavaScript remains readable. Permissions, ownership, exam timing and grading must always be enforced by the server. A clean browser console is a useful check and does not prove that a system has no vulnerabilities.

Run `npm run typecheck` and `npm run build` before reviewing a change. Expected validation and access failures may appear as 400, 401, 403 or 422 responses in the Network panel. Do not convert those failures into successful responses to make diagnostics look empty.
