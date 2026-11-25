namespace AucaExamPortal.Domain.Exams;

public sealed class ExamSection
{
    private ExamSection() => Title = string.Empty;

    internal ExamSection(int examId, string title, int displayOrder)
    {
        ExamId = examId;
        Title = title.Trim();
        DisplayOrder = displayOrder;
    }

    public int Id { get; private set; }
    public int ExamId { get; private set; }
    public string Title { get; private set; }
    public int DisplayOrder { get; private set; }
    public ICollection<ExamSelectionRule> Rules { get; private set; } = [];
    public ICollection<ExamSectionQuestion> Questions { get; private set; } = [];
}
