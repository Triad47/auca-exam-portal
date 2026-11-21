# How the features connect

This page is for the people building Questions and Grading and the Exam Room. It lists the services from Platform and Results that your code calls, and what each one expects. Use these services. Do not read or write their tables directly (see the architecture rules in [CONTRIBUTING.md](../CONTRIBUTING.md#3-architecture-rules)).

## Exam sessions (Scheduling)

An `ExamSession` is one sitting of an exam: course, start time, duration, room and invigilators. The exam officer creates sessions.

* **Exams feature:** link your exam paper to a session by its `ExamSessionId`. A paper can only be sat during its session.
* **Exam room:** a student's own end time is `session.EndsAtFor(extraTimePercent)`. Read their extra time from `AccommodationService` (or the `Accommodations` table through a query in Scheduling). The server decides when time is up, never the browser.
* `ScheduleService.ListUpcomingForCurrentStudentAsync` already lists a student's upcoming sessions with their personal end time.

## Recording marks (Results)

Grading sends every mark to Results through one method:

```csharp
await resultService.RecordAsync(
    new RecordResultRequest(examSessionId, studentId, score, maxScore, "Graded"),
    cancellationToken);
```

* Call it once per student per session when grading is complete, with the total score for the exam.
* To change a mark later, call it again with a reason such as `"Essay remarked"`. Never update a row. The latest entry is the current mark, and the old one stays in the tamper evident chain.
* It refuses students who are not enrolled in the session's course, and scores outside 0 to `maxScore`.
* The signed in user is recorded as the person who entered the mark.

Students see nothing until the exam officer publishes the session's results. After that, appeals and transcripts work without any extra code in your features.

## Emails

To email someone, call `Notifier.Queue(to, subject, body)` before your `SaveChangesAsync`. The email is saved with your change and sent in the background, so a broken mail server never breaks your feature.

## Audit log

Every staff action that changes data calls `AuditLog.Record(action, entityType, entityId, details)` before saving. Follow the existing names, for example `QuestionApproved` or `ExamPublished`.
