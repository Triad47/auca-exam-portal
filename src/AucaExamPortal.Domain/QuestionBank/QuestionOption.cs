namespace AucaExamPortal.Domain.QuestionBank;

public sealed class QuestionOption
{
    private QuestionOption()
    {
        Text = string.Empty;
    }

    internal QuestionOption(int questionId, string text, int displayOrder, bool isCorrect)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentOutOfRangeException.ThrowIfNegative(displayOrder);
        QuestionId = questionId;
        Text = text.Trim();
        DisplayOrder = displayOrder;
        IsCorrect = isCorrect;
    }

    public int Id { get; private set; }

    public int QuestionId { get; private set; }

    public string Text { get; private set; }

    public int DisplayOrder { get; private set; }

    public bool IsCorrect { get; private set; }
}
