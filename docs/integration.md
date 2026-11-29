# How the features connect

This page is for the people building Questions and Grading and the Exam Room. It lists the services from Platform and Results that your code calls, and what each one expects. Use these services. Do not read or write their tables directly (see the architecture rules in [CONTRIBUTING.md](../CONTRIBUTING.md#3-architecture-rules)).

## Exam sessions (Scheduling)

An `ExamSession` is one sitting of an exam: course, start time, duration, room and invigilators. The exam officer creates sessions.

* **Exams feature:** link your exam paper to a session by its `ExamSessionId`. A paper can only be sat during its session.
* **Exam room:** a student's own end time is `session.EndsAtFor(extraTimePercent)`. Read their extra time from `AccommodationService` (or the `Accommodations` table through a query in Scheduling). The server decides when time is up, never the browser.
* A background worker checks active attempts every 15 seconds. It records expired attempts on the next check and stores each student's calculated deadline as the submission time, even if the browser is closed.
* `ScheduleService.ListUpcomingForCurrentStudentAsync` already lists a student's upcoming sessions with their personal end time.

## Exam room contract (Questions and Grading)

Person 2 provides these Application services. This contract is proposed for Person 3's review; no agreement with Person 3 has been recorded yet.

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

## Exam papers (Questions and Exams)

The exam room gets the paper for a session through `IExamPaperService`:

```csharp
var paper = await examPaperService.GetPaperForSessionAsync(examSessionId, cancellationToken);
```

* Person 2 owns the Exams feature and provides `ExamPaperService`.
* Until Person 2 builds the live service, the exam room uses `FakeExamPaperService`.
* Correct answers are never sent to the browser or included in `ExamPaperDto`.
* An `ExamPaperDto` contains:
  * `ExamSessionId`: links the paper to its sitting.
  * `Title`: name of the paper (e.g. "Final Examination").
  * `Instructions`: guidance for students (e.g. "Answer all questions. Calculators are permitted.").
  * `TotalMarks`: sum of marks across all questions.
  * `Questions`: list of `PaperQuestionDto` in presentation order.
* Each `PaperQuestionDto` contains:
  * `QuestionId`: unique question identifier.
  * `QuestionNumber`: 1-based order in the paper.
  * `Prompt`: the question text shown to the student.
  * `Type`: `MultipleChoice`, `ShortAnswer`, `Essay`, or `Code`.
  * `Marks`: mark allocation for the question.
  * `Choices`: list of `QuestionChoiceDto(string Key, string Text)` for multiple choice questions, empty for other types.

## Grading entry point (Grading)

When a student submits an attempt or the server auto-submits on time expiration, the exam room calls Person 2's grading service:

```csharp
await gradingService.GradeAttemptAsync(attemptId, cancellationToken);
```

* Person 2 processes auto-gradable questions immediately and queues open questions for lecturer review.
* Once grading completes, Person 2 records the final marks through `ResultService.RecordAsync`.

## Emails

To email someone, call `Notifier.Queue(to, subject, body)` before your `SaveChangesAsync`. The email is saved with your change and sent in the background, so a broken mail server never breaks your feature.

## Audit log

Every staff action that changes data calls `AuditLog.Record(action, entityType, entityId, details)` before saving. Follow the existing names, for example `QuestionApproved` or `ExamPublished`.
