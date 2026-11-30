# Questions and grading

Lecturers open **My courses**, choose **Open question bank**, and add questions. The course must be assigned to that lecturer. Questions support multiple choice, multiple response, true or false, one blank, numeric answers with absolute tolerance, short answers and essays.

## Staff workflow

1. Add a question with a topic, difficulty and marks. Choice questions need correct options. Text questions need accepted alternatives. Numeric questions need an answer and tolerance. Essays need marking guidance and rubric criteria whose marks total the question marks.
2. Save the draft, return to the question bank, and choose **Submit question**.
3. A different moderator opens **Questions to review** and approves the question or returns it with a comment explaining what to change. Editing an approved question returns it to draft.
4. Open **Exam builder**, create an exam for an upcoming session, and add sections. Add approved questions explicitly or add random selection rules. Each rule specifies a topic, difficulty, count, marks per question and optionally a type.
5. Choose **Publish exam**. Publication checks approval and pool sizes. Explicit questions are excluded from random pools. Random pools must not overlap, so no question can be selected twice. Every student receives the same maximum marks. Published exams cannot be edited.
6. After the exam room submits answers, open **Grading queue**. Objective answers are already scored. Open each essay, score every rubric criterion, and save the essay grade.
7. Review the student's total and choose **Record total**. This calls Results with the session, student, total, maximum and reason `Graded`. The exam officer still controls result publication.

## Why the model works this way

`Question` stores the course, question text, marks and moderation state. Options and accepted text alternatives are separate children because a question may have several. Essay rubric criteria are separate children so each criterion has its own maximum marks.

Lecturer access follows `CourseLecturer`, rather than the creator ID. Lecturers assigned to the same course share its bank. The creator ID preserves authorship. Moderators cannot approve questions they authored. Staff changes write audit entries, including every approval and essay grade.

Publication freezes the approved content and answer keys on the server. Each student's paper then saves its selected questions and shuffled option order. Reopening a paper returns the saved order. Later bank edits do not change a published exam or a saved paper. Papers have distinct IDs; randomization does not promise that two students can never happen to receive the same ordering.

The exam room receives a separate DTO containing only display content and IDs. Grading reads the saved server snapshot, so marks use the exact questions and options presented to the student. The proposed service signatures and scoring rules are in [integration.md](integration.md#exam-room-contract-questions-and-grading). Person 3 still needs to review that contract and connect the exam room's final submission.

Finalization stages the grading completion marker and audit entry before calling `ResultService.RecordAsync`. Results saves the shared unit of work while holding its append lock. The result entry and completion marker therefore save together, and retrying a completed finalization does not append another result. Saved audit entries cannot be discarded. A declined result validation discards only the pending audit entry.

Submission retries preserve the first accepted answers. They do not reopen an exam or replace a submission. The exam room owns autosave and the decision to submit when time expires. Recorded grades use the existing Results correction and appeal process; these pages do not edit recorded totals.

## Validation

```powershell
dotnet build
dotnet test
dotnet ef database update --project src/AucaExamPortal.Infrastructure --startup-project src/AucaExamPortal.Web
```

The feature migrations are `AddQuestionBank`, `AddExamBuilderAndPapers` and `AddGrading`. Database service tests use the real EF context with SQLite, following `TestWorld` and `TestDatabase`. Grading expectations are written explicitly, including partial marks, empty answers, tolerance boundaries, rubric limits and the final total. The suite also checks ownership, audit entries, immutable papers and duplicate submission/finalization retries.

Changes to shared Domain entities, persistence, service registration and navigation need the lead's review before merging. Keep the question bank, exam builder and grading changes in separate reviewable commits or pull requests when integrating this work.
