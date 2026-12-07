using System.Collections.Concurrent;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;

namespace AucaExamPortal.Web.Hubs;

// A live connection keeps the sign in it opened with for hours, so a deactivated invigilator, or one whose role was
// taken away, could still force submit or warn students until the browser closed. Pages notice such changes within
// a minute through the security stamp; every hub call checks the same stamp against the database.
// Each connection also holds server memory, so one person may keep only a few open at once.
public sealed class CurrentSignInHubFilter(SignInManager<ApplicationUser> signInManager) : IHubFilter
{
    public const string Ended = "Your sign in has changed. Reload the page and sign in again.";
    public const string TooMany = "Too many live connections are open for your account. Close other portal tabs, then reload this page.";

    // An invigilator may watch a session in a few tabs; nobody needs more than this at once.
    public const int MaxConnectionsPerPerson = 10;

    // The portal runs as one server process (see rate-limits-and-abuse.md), so a count in memory is complete.
    private static readonly ConcurrentDictionary<string, int> OpenConnections = new();
    private const string CountedKey = "counted";

    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var caller = invocationContext.Context;
        if (caller.User is not { } user || await signInManager.ValidateSecurityStampAsync(user) is null)
        {
            caller.Abort();
            throw new HubException(Ended);
        }

        return await next(invocationContext);
    }

    public async Task OnConnectedAsync(HubLifetimeContext context, Func<HubLifetimeContext, Task> next)
    {
        var person = context.Context.UserIdentifier ?? context.Context.ConnectionId;
        if (OpenConnections.AddOrUpdate(person, 1, (_, open) => open + 1) > MaxConnectionsPerPerson)
        {
            Release(person);
            throw new HubException(TooMany);
        }

        context.Context.Items[CountedKey] = person;
        await next(context);
    }

    public async Task OnDisconnectedAsync(HubLifetimeContext context, Exception? exception, Func<HubLifetimeContext, Exception?, Task> next)
    {
        if (context.Context.Items.TryGetValue(CountedKey, out var person) && person is string counted)
        {
            Release(counted);
        }

        await next(context, exception);
    }

    private static void Release(string person)
    {
        if (OpenConnections.AddOrUpdate(person, 0, (_, open) => open - 1) <= 0)
        {
            OpenConnections.TryRemove(new KeyValuePair<string, int>(person, 0));
        }
    }
}
