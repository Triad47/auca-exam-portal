namespace AucaExamPortal.Domain.QuestionBank;

public sealed class QuestionRubricCriterion
{
    private QuestionRubricCriterion() => Description = string.Empty;

    internal QuestionRubricCriterion(int questionId, string description, decimal marks, int displayOrder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(marks);
        QuestionId = questionId;
        Description = description.Trim();
        Marks = marks;
        DisplayOrder = displayOrder;
    }

    public int Id { get; private set; }
    public int QuestionId { get; private set; }
    public string Description { get; private set; }
    public decimal Marks { get; private set; }
    public int DisplayOrder { get; private set; }
}
