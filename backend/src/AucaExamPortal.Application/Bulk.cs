namespace AucaExamPortal.Application;

// The outcome of one action applied to several items. Each item goes through the same service method, checks and
// audit entry as when it is done one at a time, so selecting many never skips a rule.
public sealed record BulkOutcome(int Succeeded, IReadOnlyList<string> Failures, int AlreadyDone = 0);

public static class Bulk
{
    // A page shows at most a few dozen rows, so more than this in one request is not a person selecting.
    public const int MaxItems = 200;

    // alreadyDone skips items that need no change, such as an account that is already active, so they are neither
    // counted as done nor written to the audit log again.
    public static async Task<BulkOutcome> RunAsync<T>(IEnumerable<T> items, Func<T, Task<Result>> action, Func<T, Task<bool>>? alreadyDone = null)
    {
        var selected = items.Distinct().ToList();
        if (selected.Count == 0)
        {
            return new BulkOutcome(0, ["Nothing was selected. Tick at least one row, then try again."]);
        }

        if (selected.Count > MaxItems)
        {
            return new BulkOutcome(0, [$"Select {MaxItems} or fewer at a time."]);
        }

        var succeeded = 0;
        var unchanged = 0;
        var failures = new List<string>();
        foreach (var item in selected)
        {
            if (alreadyDone is not null && await alreadyDone(item))
            {
                unchanged++;
                continue;
            }

            var result = await action(item);
            if (result.Succeeded) { succeeded++; }
            else { failures.Add(result.Error ?? "It could not be done."); }
        }

        return new BulkOutcome(succeeded, failures, unchanged);
    }
}
