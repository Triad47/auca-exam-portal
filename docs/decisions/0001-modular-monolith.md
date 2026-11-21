# 1. A modular monolith on Clean Architecture

**Status:** Accepted, November 2026

## Context

The portal is a class project built by three students in one semester. It must stay available during live exams, be simple to run on one server, and let three people work in parallel without editing the same files.

## Options considered

1. **Microservices.** Separate services for exams, grading and results. Rejected: separate deployments and network calls between services add failure points during a live exam, and three people cannot operate them well.
2. **One project with shared `Services` and `Models` folders.** Rejected: everyone edits the same folders, and business rules leak into pages.
3. **A modular monolith on Clean Architecture.** One application and one deployment, split into four projects (`Domain`, `Application`, `Infrastructure`, `Web`) and grouped by feature inside each project.

## Decision

We use option 3. Each feature (`Academic`, `QuestionBank`, `Exams`, `Attempts`, `Integrity`, `Grading`, `Results`) has one owner. A feature reaches another only through its public Application service and writes only its own tables.

We do not split features into separate projects or databases. Folders plus these rules give the same separation with less setup.

## Consequences

* Business rules can be unit tested without a web server or a real database.
* Each team member works mostly inside their own feature folders, so merge conflicts are rare.
* There is one deployment and one database to look after during exams.
* If the system ever grows, a feature can be moved into its own service later, because its boundaries are already clean.
