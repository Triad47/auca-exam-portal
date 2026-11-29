# How the features connect

This page is for the people building Questions and Grading and the Exam Room. It lists the services from Platform and Results that your code calls, and what each one expects. Use these services. Do not read or write their tables directly (see the architecture rules in [CONTRIBUTING.md](../CONTRIBUTING.md#3-architecture-rules)).

## Exam sessions (Scheduling)

An `ExamSession` is one sitting of an exam: course, start time, duration, room and invigilators. The exam officer creates sessions.

* **Exams feature:** link your exam paper to a session by its `ExamSessionId`. A paper can only be sat during its session.
* **Exam room:** a student's own end time is `session.EndsAtFor(extraTimePercent)`. Read their extra time from `AccommodationService` (or the `Accommodations` table through a query in Scheduling). The server decides when time is up, never the browser.
* A background worker checks active attempts every 15 seconds. It records expired attempts on the next check and stores each student's calculated deadline as the submission time, even if the browser is closed.
* `ScheduleService.ListUpcomingForCurrentStudentAsync` already lists a student's upcoming sessions with their personal end time.

## Exam room contract (Questions and Grading)

Person 2 provides these Application services and the exam room uses them. This is the agreed contract.

```csharp
Task<Result<ExamPaperDto>> ExamPaperService.GetOrCreateAsync(
    int examSessionId, CancellationToken cancellationToken);

Task<Result> GradingService.SubmitAsync(
    Guid paperId, IReadOnlyList<PaperAnswerDto> answers, CancellationToken cancellationToken);
```

Both methods use the signed in student. Do not pass a student ID from the browser. Paper generation checks enrollment, publication and the student's session window, including extra time. Retries return the same saved paper and order. The student DTO contains paper, section, question and option IDs, question text, type and marks. It has no correct answers, accepted answers, numeric tolerance or marking guidance.

`PaperAnswerDto` contains `QuestionId` (the paper question GUID), `OptionIds` (paper option GUIDs), and `Text`. Use option IDs for choice questions, `true` or `false` text for true/false, invariant decimal text for numeric questions, and text for the remaining types. Missing answers count as empty. The exam room owns autosave, deadlines and final submission; submit its saved final answers once. A retry of an accepted submission preserves the original answers.

Grading computes objective marks on submission. Lecturers review essays using the saved rubric, then use `GradingService.FinalizeAsync` to record the total through Results. Objective-only submissions are also confirmed by a lecturer, so Results records a staff member as the person entering the mark. Student submission responses contain no scores or answer keys.

Short answers and single-blank questions match accepted alternatives after trimming and ignoring case. Multiple response marks use the fraction of correct options selected minus the fraction of incorrect options selected, floored at zero and rounded to two decimal places. If every option is correct, only the correct fraction is used. Selecting every option earns zero when incorrect options exist. Numeric tolerance is absolute and inclusive. Empty answers receive zero. Essays use rubric criteria whose maximum marks sum to the question marks.

Published exams preserve approved question content and answer keys on the server. Each saved paper preserves its selection and shuffled orders. Later question-bank edits cannot change those papers.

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

## How the exam room uses them (Attempts)

`AttemptService` is the only code that creates or changes attempts.

* Starting an attempt calls `ExamPaperService.GetOrCreateAsync` once and stores the paper ID on the attempt. Resuming reads that saved paper again, so extra time from an invigilator never locks a student out of their own paper.
* Autosave checks every answer against the saved paper: the question must be on it, option IDs must belong to that question, a multiple choice question takes one option, and true or false takes the text `true` or `false`.
* Every way an attempt ends (the student submits, the server deadline passes, an invigilator forces it) marks the attempt submitted and hands the saved answers to grading in one database transaction. If grading rejects them, nothing is saved and the server tries again on its next round.
* Background submission and invigilator actions have no signed in student, so they use the internal `GradingService.SubmitAttemptAsync` and `AttemptService.ForceSubmitAsync` / `ExtendTimeAsync`. These are `internal` so pages cannot call them.
* The Integrity feature never writes attempt rows. `ExamMonitoringService` checks the invigilator is assigned to the session, then calls `AttemptService`.
* The invigilator monitor reads attempts through `AttemptService.ListForSessionAsync`, which works out each deadline (session length, extra time and invigilator minutes) in the same place the server timer does, so the monitor and the timer always agree.
* `IntegrityService.RecordEventAsync` accepts only what a browser can see: tab switches, leaving full screen and copy or paste. Network mismatches are found by the server (`CheckNetworkAsync`, once per attempt) and warnings come from invigilators, so a student cannot forge either.

## Helpers other features use (Scheduling)

* `ScheduleService.IsAssignedInvigilatorAsync(sessionId, userId)` answers whether someone invigilates a session. Use it instead of reading session tables.
* `ScheduleService.GetSessionNamesAsync(sessionIds)` returns labels such as "SENG 2111 Final exam" for lists, so pages never show bare session numbers.

## Emails

To email someone, call `Notifier.Queue(to, subject, body)` before your `SaveChangesAsync`. The email is saved with your change and sent in the background, so a broken mail server never breaks your feature.

## Audit log

Every staff action that changes data calls `AuditLog.Record(action, entityType, entityId, details)` before saving. Follow the existing names, for example `QuestionApproved` or `ExamPublished`.
