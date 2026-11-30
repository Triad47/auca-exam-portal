using AucaExamPortal.Application.Results;

namespace AucaExamPortal.Web.Pages.Shared;

public static class ResultNames
{
    public static string Missing(MissingMarkReason reason) => reason switch
    {
        MissingMarkReason.Absent => "Absent",
        MissingMarkReason.NotOpened => "Did not open the exam",
        MissingMarkReason.Writing => "Still writing",
        MissingMarkReason.WaitingForGrading => "Submitted, waiting for grading",
        MissingMarkReason.EssaysToGrade => "Essays not graded yet",
        MissingMarkReason.NotRecorded => "Graded, total not recorded",
        _ => "No mark",
    };

    // What the exam office can do about each reason, in a few words.
    public static string NextStep(MissingMarkReason reason) => reason switch
    {
        MissingMarkReason.Absent => "Marked absent by the invigilator.",
        MissingMarkReason.NotOpened => "No attendance mark. Check with the invigilator.",
        MissingMarkReason.Writing => "The exam is still open for this student.",
        MissingMarkReason.WaitingForGrading or MissingMarkReason.EssaysToGrade => "Waiting for the lecturer.",
        MissingMarkReason.NotRecorded => "The lecturer needs to record the total.",
        _ => string.Empty,
    };
}
