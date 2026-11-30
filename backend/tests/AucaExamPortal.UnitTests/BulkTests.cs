using AucaExamPortal.Application;

namespace AucaExamPortal.UnitTests;

public sealed class BulkTests
{
    [Fact]
    public async Task RunAsync_SomeFail_CountsSuccessesAndKeepsEachReason()
    {
        var outcome = await Bulk.RunAsync([1, 2, 3, 4], id =>
            Task.FromResult(id % 2 == 0 ? Result.Failure($"Item {id} is locked.") : Result.Success()));

        Assert.Equal(2, outcome.Succeeded);
        Assert.Equal(["Item 2 is locked.", "Item 4 is locked."], outcome.Failures);
    }

    [Fact]
    public async Task RunAsync_SameItemTwice_ActsOnItOnce()
    {
        var calls = 0;
        var outcome = await Bulk.RunAsync(["a", "a", "b"], _ => { calls++; return Task.FromResult(Result.Success()); });

        Assert.Equal(2, calls);
        Assert.Equal(2, outcome.Succeeded);
    }

    [Fact]
    public async Task RunAsync_NothingSelected_ExplainsWhatToDo()
    {
        var outcome = await Bulk.RunAsync(Array.Empty<int>(), _ => Task.FromResult(Result.Success()));

        Assert.Equal(0, outcome.Succeeded);
        Assert.Contains("Tick at least one row", Assert.Single(outcome.Failures));
    }

    [Fact]
    public async Task RunAsync_MoreThanAPersonWouldSelect_DoesNothing()
    {
        var calls = 0;
        var outcome = await Bulk.RunAsync(Enumerable.Range(1, Bulk.MaxItems + 1), _ => { calls++; return Task.FromResult(Result.Success()); });

        Assert.Equal(0, calls);
        Assert.Equal(0, outcome.Succeeded);
    }
}
