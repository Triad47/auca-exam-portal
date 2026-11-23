using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.Grading;
using AucaExamPortal.Domain.QuestionBank;

namespace AucaExamPortal.UnitTests.Grading;

public sealed class ObjectiveGraderTests
{
    private static readonly Guid QuestionId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid FirstOption = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private static readonly Guid SecondOption = Guid.Parse("00000000-0000-0000-0000-000000000003");
    private static readonly Guid ThirdOption = Guid.Parse("00000000-0000-0000-0000-000000000004");
    private static readonly Guid FourthOption = Guid.Parse("00000000-0000-0000-0000-000000000005");

    [Theory]
    [InlineData("3.9", 4)]
    [InlineData("4.1", 4)]
    [InlineData("4", 4)]
    [InlineData("4e0", 4)]
    [InlineData("4.10001", 0)]
    [InlineData("3.89999", 0)]
    [InlineData("4,0", 0)]
    [InlineData("NaN", 0)]
    [InlineData("Infinity", 0)]
    [InlineData("not a number", 0)]
    [InlineData("", 0)]
    [InlineData(null, 0)]
    public void Grade_NumericTolerance_AwardsExpectedMarks(string? answer, int expected)
    {
        Assert.Equal((decimal)expected, ObjectiveGrader.Grade(Question(QuestionType.Numeric), new(QuestionId, [], answer)));
    }

    [Fact]
    public void Grade_NumericZeroTolerance_RequiresExactValue()
    {
        var question = Question(QuestionType.Numeric);
        question = question with { Content = question.Content with { NumericTolerance = 0m } };
        Assert.Equal(4m, ObjectiveGrader.Grade(question, new(QuestionId, [], "4")));
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [], "4.00001")));
    }

    [Fact]
    public void Grade_NumericDistanceOverflow_AwardsZero()
    {
        var question = Question(QuestionType.Numeric);
        question = question with { Content = question.Content with { NumericAnswer = decimal.MinValue, NumericTolerance = decimal.MaxValue } };
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [], "79228162514264337593543950335")));
    }

    [Theory]
    [InlineData("true", 4)]
    [InlineData(" TRUE ", 4)]
    [InlineData("false", 0)]
    [InlineData("yes", 0)]
    [InlineData("", 0)]
    [InlineData(null, 0)]
    public void Grade_TrueFalse_AwardsExpectedMarks(string? answer, int expected) =>
        Assert.Equal((decimal)expected, ObjectiveGrader.Grade(Question(QuestionType.TrueFalse), new(QuestionId, [], answer)));

    [Theory]
    [InlineData(QuestionType.FillInTheBlank)]
    [InlineData(QuestionType.ShortAnswer)]
    public void Grade_TextAlternatives_TrimsAndIgnoresCase(QuestionType type)
    {
        var question = Question(type);
        Assert.Equal(4m, ObjectiveGrader.Grade(question, new(QuestionId, [], " atomicity ")));
        Assert.Equal(4m, ObjectiveGrader.Grade(question, new(QuestionId, [], "ATOMIC")));
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [], "durability")));
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [], " ")));
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [], null)));
    }

    [Fact]
    public void Grade_MultipleChoice_RequiresOneCorrectOption()
    {
        var question = Question(QuestionType.MultipleChoice);
        Assert.Equal(4m, ObjectiveGrader.Grade(question, new(QuestionId, [FirstOption], null)));
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [ThirdOption], null)));
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [FirstOption, ThirdOption], null)));
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [], null)));
    }

    [Fact]
    public void Grade_MultipleResponse_AwardsPartialMarksAndFloorsAtZero()
    {
        var question = Question(QuestionType.MultipleResponse);
        Assert.Equal(4m, ObjectiveGrader.Grade(question, new(QuestionId, [FirstOption, SecondOption], null)));
        Assert.Equal(2m, ObjectiveGrader.Grade(question, new(QuestionId, [FirstOption], null)));
        Assert.Equal(2m, ObjectiveGrader.Grade(question, new(QuestionId, [FirstOption, SecondOption, ThirdOption], null)));
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [FirstOption, ThirdOption, FourthOption], null)));
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [FirstOption, SecondOption, ThirdOption, FourthOption], null)));
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [], null)));
    }

    [Fact]
    public void Grade_MultipleResponseFraction_RoundsToTwoDecimalPlaces()
    {
        var question = Question(QuestionType.MultipleResponse);
        question = question with
        {
            Content = question.Content with { Marks = 1m },
            Options = [new(FirstOption, "A", true), new(SecondOption, "B", true), new(ThirdOption, "C", true)],
        };
        Assert.Equal(0.33m, ObjectiveGrader.Grade(question, new(QuestionId, [FirstOption], null)));
        Assert.Equal(0.67m, ObjectiveGrader.Grade(question, new(QuestionId, [FirstOption, SecondOption], null)));
    }

    [Fact]
    public void Grade_Essay_EmptyAnswerGetsZeroAndNonemptyAnswerNeedsLecturer()
    {
        var question = Question(QuestionType.Essay);
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [], null)));
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [], " ")));
        Assert.Null(ObjectiveGrader.Grade(question, new(QuestionId, [], "Transactions preserve atomicity.")));
    }

    private static PaperQuestionSnapshot Question(QuestionType type)
    {
        var content = QuestionBank.QuestionBankServiceTests.Request(1, type) with { AcceptedAnswers = ["Atomicity", "Atomic"] };
        return new(QuestionId, 1, content,
            [new(FirstOption, "Atomicity", true), new(SecondOption, "Durability", type == QuestionType.MultipleResponse), new(ThirdOption, "Latency", false), new(FourthOption, "Speed", false)]);
    }

    [Fact]
    public void Grade_TrueFalseCorrectAnswerIsFalse_AwardsMarksForFalse()
    {
        var question = Question(QuestionType.TrueFalse);
        question = question with { Content = question.Content with { TrueFalseAnswer = false } };
        Assert.Equal(4m, ObjectiveGrader.Grade(question, new(QuestionId, [], "false")));
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [], "true")));
    }

    [Fact]
    public void Grade_MultipleResponseUnequalOptionCounts_SelectingEverythingEarnsZero()
    {
        var question = Question(QuestionType.MultipleResponse);
        question = question with { Options = [new(FirstOption, "A", true), new(SecondOption, "B", true), new(ThirdOption, "C", true), new(FourthOption, "D", false)] };
        Assert.Equal(0m, ObjectiveGrader.Grade(question, new(QuestionId, [FirstOption, SecondOption, ThirdOption, FourthOption], null)));
        Assert.Equal(4m, ObjectiveGrader.Grade(question, new(QuestionId, [FirstOption, SecondOption, ThirdOption], null)));
    }
}
