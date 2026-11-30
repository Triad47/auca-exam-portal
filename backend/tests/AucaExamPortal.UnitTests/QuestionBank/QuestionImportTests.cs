using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.QuestionBank;

public sealed class QuestionImportTests : IDisposable
{
    private const string Heading = "Type,Question,Topic,Difficulty,Marks,Options,Correct,Accepted answers,Numeric answer,Tolerance,Marking guidance,Rubric";
    private readonly TestWorld _world = new();

    public QuestionImportTests()
    {
        _world.Programming.AssignLecturer(_world.Lecturer.Id);
        _world.Database.Context.SaveChanges();
        _world.SignInAs(_world.Lecturer);
    }

    [Fact]
    public async Task ImportAsync_TemplateExamplesWithoutTheirHash_ImportOneDraftOfEveryType()
    {
        var csv = string.Join("\r\n", QuestionImport.Template().Split("\r\n")
            .Select(line => line.StartsWith("# ", StringComparison.Ordinal) && !line.StartsWith("# How", StringComparison.Ordinal)
                && !line.StartsWith("# Type", StringComparison.Ordinal) && !line.StartsWith("# Separate", StringComparison.Ordinal) ? line[2..] : line));

        var outcome = await _world.Questions().ImportAsync(_world.Programming.Id, csv, CancellationToken.None);

        Assert.Empty(outcome.Problems);
        Assert.Equal(7, outcome.Imported);
        var saved = await _world.Database.CreateContext().Questions.Include(q => q.Options).Include(q => q.Rubric).ToListAsync();
        Assert.Equal(Enum.GetValues<QuestionType>().Order(), saved.Select(q => q.Type).Order());
        Assert.All(saved, q => Assert.Equal(QuestionStatus.Draft, q.Status));
        Assert.True(saved.Single(q => q.Type == QuestionType.MultipleChoice).Options.First().IsCorrect);
        Assert.Equal(10m, saved.Single(q => q.Type == QuestionType.Essay).Rubric.Sum(c => c.Marks));
        Assert.Equal(7, await _world.Database.CreateContext().AuditEntries.CountAsync(e => e.Action == "QuestionImported"));
    }

    [Fact]
    public async Task ImportAsync_TemplateAsDownloaded_ImportsNothingAndSaysWhy()
    {
        var outcome = await _world.Questions().ImportAsync(_world.Programming.Id, QuestionImport.Template(), CancellationToken.None);

        Assert.Equal(0, outcome.Imported);
        Assert.Contains("no questions", Assert.Single(outcome.Problems));
    }

    [Fact]
    public async Task ImportAsync_SomeRowsWrong_ListsEveryRowAndSavesNothing()
    {
        var csv = string.Join("\n",
            Heading,
            "Multiple choice,Pick the key,Keys,Easy,2,A | B,1",
            "Riddle,What is it?,Keys,Easy,1",
            "Multiple choice,Pick one,Keys,Easy,2,A | B,5",
            "Essay,Explain,Keys,Hard,10,,,,,,Guide,Point one = 4 | Point two = 4",
            "Short answer,Name it,Keys,Hard,abc,,,x");

        var outcome = await _world.Questions().ImportAsync(_world.Programming.Id, csv, CancellationToken.None);

        Assert.Equal(0, outcome.Imported);
        Assert.Collection(outcome.Problems,
            p => Assert.StartsWith("Row 3: the type \"Riddle\"", p),
            p => Assert.StartsWith("Row 4: Correct must be option numbers from 1 to 2", p),
            p => Assert.StartsWith("Row 5: Add 1 to 20 rubric criteria", p),
            p => Assert.StartsWith("Row 6: enter the marks as a number", p));
        Assert.Empty(await _world.Database.CreateContext().Questions.ToListAsync());
    }

    [Fact]
    public async Task ImportAsync_FrenchExcelWithSemicolonsAndQuotedText_Imports()
    {
        var csv = Heading.Replace(',', ';') + "\r\n" +
            "Numeric;\"Compute 1,5 + 1; give one decimal\";Arithmetic;Medium;1,5;;;;2,5;0,1\r\n" +
            "True or false;\"A \"\"key\"\" can be\nempty\";Keys;Easy;1;;FAUX";

        var outcome = await _world.Questions().ImportAsync(_world.Programming.Id, csv, CancellationToken.None);

        Assert.Empty(outcome.Problems);
        var saved = await _world.Database.CreateContext().Questions.OrderBy(q => q.Id).ToListAsync();
        Assert.Equal(1.5m, saved[0].Marks);
        Assert.Equal(2.5m, saved[0].NumericAnswer);
        Assert.Equal("A \"key\" can be\nempty", saved[1].Text);
        Assert.False(saved[1].TrueFalseAnswer);
    }

    [Fact]
    public async Task ImportAsync_CourseNotTaughtByTheLecturer_IsRefused()
    {
        var outcome = await _world.Questions().ImportAsync(_world.Programming.Id + 999, QuestionImport.Template(), CancellationToken.None);

        Assert.Equal(0, outcome.Imported);
        Assert.Contains("unavailable", Assert.Single(outcome.Problems));
    }

    public void Dispose() => _world.Dispose();
}
