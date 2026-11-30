# Transcript preview, PDF and verification

Students can preview a transcript on the Transcripts page, open its PDF in a new tab, or download it. All three paths use the same owned transcript and published result records. Creating a transcript still requires the existing protected POST operation.

## PDF presentation

The document includes the institution logo and name, student details, issue date, verification code, QR code, results table, grade key, credit weighted summary and page numbers. The renderer uses the uploaded logo when configured, otherwise the bundled institution logo. The HTML preview follows the existing design tokens and uses a versioned logo URL so a branding change is visible without waiting for a cached image to expire.

Long institution names and student names wrap within the layout. Results tables repeat their column headings on each page. A result row stays together instead of splitting across a page boundary. The institution header and verification QR code repeat on subsequent pages.

The summary describes the listed examination results. Credits represented sum the credits on those rows; repeated examinations for one course therefore contribute repeated credits. This is not an earned credit count or a GPA. The summary grade uses the existing percentage grade bands, without changing stored marks, result history or grading rules.

## Viewing and downloading

`GET /Student/Transcripts?handler=View&id=...` returns an inline PDF. `handler=Download` returns an attachment. Both check transcript ownership before rendering and send `Cache-Control: no-store`. File names support institution short names containing Unicode characters.

Only the inline PDF response permits the browser's own PDF viewer through its Content Security Policy. Ordinary HTML and attachment responses retain the existing policy with `object-src 'none'`. No script permission was added to the portal's HTML pages.

Viewing and downloading share the existing limit of ten PDF requests per minute per authenticated person. The HTML preview remains available when that limit is exhausted. Examination saving, submission, authentication and other rate policies are unchanged by this feature.

## QR authenticity check

The QR image contains an absolute URL to `/Verify?code=...`. Opening that URL performs verification immediately, without requiring sign in or another form submission. The existing public verification rate limit remains in place.

The verification service reports:

* Genuine when the recorded transcript hashes still match the protected result chain and no newer result supersedes a listed entry.
* Out of date when a listed result has been corrected since issue.
* Do not rely on this transcript when the protected records fail their integrity check.
* No transcript found when the code is unknown.

A genuine code identifies a recorded transcript. It is not a digital signature of an arbitrary PDF or photocopy carrying that code. The PDF, preview and verification page tell recipients to compare the online student details and every mark with the document they received.

The production proxy must supply the correct public scheme and host. With Next.js forwarding to an internal backend, configure `ReverseProxy__AllowedHosts__0` with the actual public hostname and trust only the actual proxy. Otherwise the framework deliberately ignores an unapproved forwarded host and a QR link can point at the backend's internal address. Do not accept arbitrary forwarded hosts to make a test pass. See [deployment](deployment.md).

Localhost QR links are suitable for local tests. A recipient scanning from another device needs a portal hostname reachable from that device, normally the deployed HTTPS origin.

## Validation on 1 December 2026

The Release solution build completed with zero warnings and zero errors. All 339 backend tests passed, including twelve transcript HTTP cases and two summary calculation tests. The Next.js production build and strict TypeScript checks passed.

The transcript HTTP tests cover inline and attachment dispositions, private response caching, uploaded branding, Unicode file names, HTML policy separation, another student's access, anonymous access, all four verification outcomes and the shared PDF rate limit. The summary tests check credit weighting, existing grade bands and an empty input without division by zero.

An isolated SQL Server database was used for browser testing. A production Next.js copy forwarded requests to a separate backend process. Both served valid PDF files. The QR codes decoded from the HTML preview and from the rasterized PDF matched, and following the decoded URL anonymously returned Genuine. The Production backend check used the explicit public host allowlist required by deployment configuration.

The standard transcript was rendered to an image and visually reviewed. A sixty result document with long institution, student, course and session names rendered across eight pages. Every result and page number was checked, and the rendered pages were reviewed for clipping and row splits. Edge displayed the PDF through Open PDF, and the preview and verification page were checked at phone width. Browser diagnostics showed no warnings or errors in these flows.

Existing running development processes and the normal portal database were left untouched. Build artifacts and the temporary frontend copy were isolated from their active folders. No production dependency, database entity or schema migration was added.
