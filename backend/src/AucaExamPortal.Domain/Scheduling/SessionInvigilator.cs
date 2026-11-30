namespace AucaExamPortal.Domain.Scheduling;

public sealed class SessionInvigilator
{
    private SessionInvigilator()
    {
        InvigilatorId = string.Empty;
    }

    internal SessionInvigilator(int examSessionId, string invigilatorId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(invigilatorId);
        ExamSessionId = examSessionId;
        InvigilatorId = invigilatorId;
    }

    public int ExamSessionId { get; private set; }

    public string InvigilatorId { get; private set; }
}
