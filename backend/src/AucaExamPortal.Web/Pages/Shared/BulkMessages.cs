using AucaExamPortal.Application;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace AucaExamPortal.Web.Pages.Shared;

public static class BulkMessages
{
    // What worked goes in the green status message, what did not in a separate problem message with the reasons,
    // so a partly successful action is never shown as a plain success.
    public static void Report(this ITempDataDictionary tempData, BulkOutcome outcome, string one, string many, string done, string? already = null)
    {
        var skipped = outcome.AlreadyDone > 0 && already is not null
            ? $"{Wording.Count(outcome.AlreadyDone, one, many)} {(outcome.AlreadyDone == 1 ? "was" : "were")} {already}."
            : null;
        if (outcome.Succeeded > 0 || skipped is not null)
        {
            tempData["StatusMessage"] = string.Join(" ",
                new[] { outcome.Succeeded > 0 ? $"{Wording.Count(outcome.Succeeded, one, many)} {done}." : null, skipped }.Where(part => part is not null));
        }

        if (outcome.Failures.Count > 0)
        {
            var reasons = string.Join(" ", outcome.Failures.Distinct().Take(3));
            tempData["ProblemMessage"] = outcome.Succeeded == 0 && outcome.Failures.Count == 1
                ? reasons
                : $"{Wording.Count(outcome.Failures.Count, one, many)} could not be {done}: {reasons}";
        }
    }
}
