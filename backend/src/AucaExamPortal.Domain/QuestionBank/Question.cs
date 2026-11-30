namespace AucaExamPortal.Domain.QuestionBank;

public enum QuestionType
{
    MultipleChoice,
    MultipleResponse,
    TrueFalse,
    FillInTheBlank,
    Numeric,
    ShortAnswer,
    Essay,
}

public enum QuestionDifficulty
{
    Easy,
    Medium,
    Hard,
}

public enum QuestionStatus
{
    Draft,
    Submitted,
    Approved,
    Returned,
}

public sealed class Question
{
    public const int MaxTextLength = 10000;
    public const int MaxTopicLength = 100;
    public const decimal MaxMarks = 1000m;
    private Question()
    {
        Text = string.Empty;
        Topic = string.Empty;
        CreatedById = string.Empty;
    }

    public Question(
        int courseId, string text, QuestionType type, string topic,
        QuestionDifficulty difficulty, decimal marks, string createdById, DateTimeOffset createdAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(courseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(topic);
        ArgumentException.ThrowIfNullOrWhiteSpace(createdById);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(marks);
        if (!Enum.IsDefined(type) || !Enum.IsDefined(difficulty))
        {
            throw new ArgumentException("Choose a defined question type and difficulty.");
        }

        CourseId = courseId;
        Text = text.Trim();
        Type = type;
        Topic = topic.Trim();
        Difficulty = difficulty;
        Marks = marks;
        CreatedById = createdById;
        CreatedAt = createdAt.ToUniversalTime();
        Status = QuestionStatus.Draft;
    }

    public int Id { get; private set; }

    public int CourseId { get; private set; }

    public string Text { get; private set; }

    public QuestionType Type { get; private set; }

    public string Topic { get; private set; }

    public QuestionDifficulty Difficulty { get; private set; }

    public decimal Marks { get; private set; }

    public string CreatedById { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public QuestionStatus Status { get; private set; }

    public string? ReturnComment { get; private set; }

    public decimal? NumericAnswer { get; private set; }

    public decimal? NumericTolerance { get; private set; }

    public bool? TrueFalseAnswer { get; private set; }

    public string? MarkingGuidance { get; private set; }

    public ICollection<QuestionOption> Options { get; private set; } = [];

    public ICollection<QuestionAcceptedAnswer> AcceptedAnswers { get; private set; } = [];

    public ICollection<QuestionRubricCriterion> Rubric { get; private set; } = [];

    public void Revise(string text, string topic, QuestionDifficulty difficulty, decimal marks)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(topic);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(marks);
        Text = text.Trim();
        Topic = topic.Trim();
        Difficulty = difficulty;
        Marks = marks;
        Status = QuestionStatus.Draft;
        ReturnComment = null;
        NumericAnswer = null;
        NumericTolerance = null;
        TrueFalseAnswer = null;
        MarkingGuidance = null;
        Options.Clear();
        AcceptedAnswers.Clear();
        Rubric.Clear();
    }

    public void AddRubricCriterion(string description, decimal marks)
    {
        RequireType(QuestionType.Essay);
        Rubric.Add(new QuestionRubricCriterion(Id, description, marks, Rubric.Count));
    }

    public void Submit()
    {
        if (Status is not (QuestionStatus.Draft or QuestionStatus.Returned))
        {
            throw new InvalidOperationException("Only a draft or returned question can be submitted.");
        }

        Status = QuestionStatus.Submitted;
    }

    public void Approve()
    {
        RequireSubmitted();
        Status = QuestionStatus.Approved;
        ReturnComment = null;
    }

    public void Return(string comment)
    {
        RequireSubmitted();
        ArgumentException.ThrowIfNullOrWhiteSpace(comment);
        Status = QuestionStatus.Returned;
        ReturnComment = comment.Trim();
    }

    private void RequireSubmitted()
    {
        if (Status != QuestionStatus.Submitted)
        {
            throw new InvalidOperationException("Only submitted questions can be moderated.");
        }
    }

    public void SetNumericAnswer(decimal answer, decimal tolerance)
    {
        RequireType(QuestionType.Numeric);
        ArgumentOutOfRangeException.ThrowIfNegative(tolerance);
        NumericAnswer = answer;
        NumericTolerance = tolerance;
    }

    public void SetTrueFalseAnswer(bool answer)
    {
        RequireType(QuestionType.TrueFalse);
        TrueFalseAnswer = answer;
    }

    public void SetMarkingGuidance(string guidance)
    {
        RequireType(QuestionType.Essay);
        ArgumentException.ThrowIfNullOrWhiteSpace(guidance);
        MarkingGuidance = guidance.Trim();
    }

    public void AddOption(string text, bool isCorrect)
    {
        if (Type is not (QuestionType.MultipleChoice or QuestionType.MultipleResponse))
        {
            throw new InvalidOperationException("Only choice questions can have options.");
        }

        Options.Add(new QuestionOption(Id, text, Options.Count, isCorrect));
    }

    public void AddAcceptedAnswer(string text)
    {
        if (Type is not (QuestionType.FillInTheBlank or QuestionType.ShortAnswer))
        {
            throw new InvalidOperationException("Only text answer questions can have accepted answers.");
        }

        AcceptedAnswers.Add(new QuestionAcceptedAnswer(Id, text));
    }

    private void RequireType(QuestionType type)
    {
        if (Type != type)
        {
            throw new InvalidOperationException($"This answer requires a {type} question.");
        }
    }
}
