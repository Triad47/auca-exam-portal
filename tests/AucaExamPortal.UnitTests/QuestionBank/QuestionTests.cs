using AucaExamPortal.Domain.QuestionBank;

namespace AucaExamPortal.UnitTests.QuestionBank;

public sealed class QuestionTests
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 11, 23, 10, 0, 0, TimeSpan.FromHours(2));

    [Theory]
    [InlineData(QuestionType.MultipleChoice)]
    [InlineData(QuestionType.MultipleResponse)]
    [InlineData(QuestionType.TrueFalse)]
    [InlineData(QuestionType.FillInTheBlank)]
    [InlineData(QuestionType.Numeric)]
    [InlineData(QuestionType.ShortAnswer)]
    [InlineData(QuestionType.Essay)]
    public void Constructor_SupportedType_CreatesDraftWithCourseAndAuthor(QuestionType type)
    {
        var question = CreateQuestion(type);

        Assert.Equal(1, question.CourseId);
        Assert.Equal("Explain transactions.", question.Text);
        Assert.Equal("Transactions", question.Topic);
        Assert.Equal(type, question.Type);
        Assert.Equal(QuestionDifficulty.Medium, question.Difficulty);
        Assert.Equal(2.5m, question.Marks);
        Assert.Equal("lecturer-1", question.CreatedById);
        Assert.Equal(QuestionStatus.Draft, question.Status);
        Assert.Equal(new DateTimeOffset(2026, 11, 23, 8, 0, 0, TimeSpan.Zero), question.CreatedAt);
        Assert.Equal(TimeSpan.Zero, question.CreatedAt.Offset);
        Assert.Null(question.NumericAnswer);
        Assert.Null(question.TrueFalseAnswer);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_NonPositiveMarks_IsRejected(int marks)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateQuestion(QuestionType.Essay, marks));
    }

    [Theory]
    [InlineData(QuestionType.MultipleChoice)]
    [InlineData(QuestionType.MultipleResponse)]
    public void AddOption_ChoiceQuestion_KeepsTextOrderAndAnswerKey(QuestionType type)
    {
        var question = CreateQuestion(type);
        question.AddOption(" Commit ", true);
        question.AddOption("Rollback", false);

        Assert.Collection(question.Options,
            option =>
            {
                Assert.Equal("Commit", option.Text);
                Assert.Equal(0, option.DisplayOrder);
                Assert.True(option.IsCorrect);
            },
            option =>
            {
                Assert.Equal("Rollback", option.Text);
                Assert.Equal(1, option.DisplayOrder);
                Assert.False(option.IsCorrect);
            });
    }

    [Fact]
    public void AddOption_Essay_IsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => CreateQuestion(QuestionType.Essay).AddOption("Commit", true));
    }

    [Theory]
    [InlineData(QuestionType.FillInTheBlank)]
    [InlineData(QuestionType.ShortAnswer)]
    public void AddAcceptedAnswer_TextQuestion_KeepsAlternativeAnswers(QuestionType type)
    {
        var question = CreateQuestion(type);
        question.AddAcceptedAnswer(" DBMS ");
        question.AddAcceptedAnswer("Database management system");

        Assert.Equal(["DBMS", "Database management system"], question.AcceptedAnswers.Select(a => a.Text).ToArray());
    }

    [Fact]
    public void AddAcceptedAnswer_NumericQuestion_IsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => CreateQuestion(QuestionType.Numeric).AddAcceptedAnswer("42"));
    }

    [Fact]
    public void SetNumericAnswer_NegativeAnswerWithZeroTolerance_PreservesBothValues()
    {
        var question = CreateQuestion(QuestionType.Numeric);
        question.SetNumericAnswer(-2.5m, 0m);

        Assert.Equal(-2.5m, question.NumericAnswer);
        Assert.Equal(0m, question.NumericTolerance);
    }

    [Fact]
    public void SetNumericAnswer_PositiveTolerance_PreservesTolerance()
    {
        var question = CreateQuestion(QuestionType.Numeric);
        question.SetNumericAnswer(3.14m, 0.01m);

        Assert.Equal(3.14m, question.NumericAnswer);
        Assert.Equal(0.01m, question.NumericTolerance);
    }

    [Fact]
    public void SetNumericAnswer_NegativeTolerance_IsRejected()
    {
        var question = CreateQuestion(QuestionType.Numeric);
        Assert.Throws<ArgumentOutOfRangeException>(() => question.SetNumericAnswer(3.14m, -0.01m));
        Assert.Null(question.NumericAnswer);
        Assert.Null(question.NumericTolerance);
    }

    [Fact]
    public void SetNumericAnswer_Essay_IsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => CreateQuestion(QuestionType.Essay).SetNumericAnswer(1m, 0m));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SetTrueFalseAnswer_BooleanAnswer_PreservesAnswer(bool answer)
    {
        var question = CreateQuestion(QuestionType.TrueFalse);
        question.SetTrueFalseAnswer(answer);

        Assert.Equal(answer, question.TrueFalseAnswer);
    }

    [Fact]
    public void SetTrueFalseAnswer_Essay_IsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => CreateQuestion(QuestionType.Essay).SetTrueFalseAnswer(true));
    }

    [Fact]
    public void SetMarkingGuidance_Essay_PreservesGuidance()
    {
        var question = CreateQuestion(QuestionType.Essay);
        question.SetMarkingGuidance(" Award marks for explaining atomicity. ");

        Assert.Equal("Award marks for explaining atomicity.", question.MarkingGuidance);
    }

    [Fact]
    public void SetMarkingGuidance_NumericQuestion_IsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => CreateQuestion(QuestionType.Numeric).SetMarkingGuidance("Explain atomicity."));
    }

    [Fact]
    public void AddOption_EmptyText_IsRejectedWithoutAddingOption()
    {
        var question = CreateQuestion(QuestionType.MultipleChoice);
        Assert.Throws<ArgumentException>(() => question.AddOption(" ", false));
        Assert.Empty(question.Options);
    }

    [Fact]
    public void AddAcceptedAnswer_EmptyText_IsRejectedWithoutAddingAnswer()
    {
        var question = CreateQuestion(QuestionType.ShortAnswer);
        Assert.Throws<ArgumentException>(() => question.AddAcceptedAnswer(" "));
        Assert.Empty(question.AcceptedAnswers);
    }

    private static Question CreateQuestion(QuestionType type, decimal marks = 2.5m) =>
        new(1, " Explain transactions. ", type, " Transactions ", QuestionDifficulty.Medium, marks, "lecturer-1", CreatedAt);
}
