namespace AucaExamPortal.Domain.Exams;

public sealed class ExamSectionQuestion
{
    private ExamSectionQuestion() { }

    public ExamSectionQuestion(int sectionId, int questionId)
    {
        ExamSectionId = sectionId;
        QuestionId = questionId;
    }

    public int Id { get; private set; }
    public int ExamSectionId { get; private set; }
    public int QuestionId { get; private set; }
}
