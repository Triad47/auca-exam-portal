---
version: 1
slug: "src-aucaexamportal-web-pages-index-cshtml"
primary_target: "src/AucaExamPortal.Web/Pages/Index.cshtml"
related_targets: []
---

## Scope

Role home screen at `/` for every signed in role: administrator, exam officer, lecturer, moderator, invigilator, student. Mode: Operate. Code-led. Extends the incumbent AUCA world (tokens.css, site.css, CONTRIBUTING.md section 7); no DESIGN.md change.

## Task

Each role opens the portal and within seconds knows the one job that matters most today, everything else waiting on them, and what is coming. Every item links straight to the page where the job is done. Real AUCA use, every role on phones as well as laptops.

## Direction contract

THESIS: The home screen is a university noticeboard that answers "what do I do now". It refuses the hero-metric dashboard of big numbers and decorative charts; counts only appear beside a job and a link.

OWN-WORLD: AUCA navy header with the logo blue accent rule, tinted page ground, surface panels with a 1px border, Source Sans 3 with 600 and 700 weights for rank, tabular figures for counts and times, status pills in the existing success, warning, danger and primary subtle tones. No cards in cards, no side accent borders, no icons above headings.

STORY: The visitor reads a greeting and date, then one plain sentence naming the most urgent job with its single primary button, then works down Needs you, glances at Coming up, and uses the role table for the rest.

FIRST VIEWPORT: Greeting h1 with the Kigali date under it. A full-width next-step panel: sentence left, primary button right. Below, two columns at desktop (Needs you wider, Coming up narrower), stacked on phones with Needs you first. Needs you rows: count in large tabular figures, title and detail, a due or status pill, the whole row a link. Coming up: a vertical timeline with day labels in primary blue.

FORM: Next step and noticeboard, rank 5 of 7 on the grounded list, dealt lead. seed:c9b3647fb1dac201

SIGNATURE: New items carry a "New" pill for their first day so fresh appeals, flags and published results are never missed.

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance
