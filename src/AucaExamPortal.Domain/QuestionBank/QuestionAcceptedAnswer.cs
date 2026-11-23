namespace AucaExamPortal.Domain.QuestionBank;

public sealed class QuestionAcceptedAnswer
{
    private QuestionAcceptedAnswer()
    {
        Text = string.Empty;
    }

    internal QuestionAcceptedAnswer(int questionId, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        QuestionId = questionId;
        Text = text.Trim();
    }

    public int Id { get; private set; }

    public int QuestionId { get; private set; }

    public string Text { get; private set; }
}
