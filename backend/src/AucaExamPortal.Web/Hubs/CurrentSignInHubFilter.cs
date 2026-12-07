using System.Collections.Concurrent;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;

namespace AucaExamPortal.Web.Hubs;

// A live connection keeps the sign in it opened with for hours, so a deactivated invigilator, or one whose role was
// taken away, could still force submit or warn students until the browser closed. Pages notice such changes within
// a minute through the security stamp; every hub call checks the same stamp against the database.
// Each connection also holds server memory, so one person may keep only a few open at once.
public sealed class CurrentSignInHubFilter(
    SignInManager<ApplicationUser> signInManager,
    IServiceScopeFactory scopeFactory,
    TimeProvider clock,
    ILogger<CurrentSignInHubFilter> logger) : IHubFilter
{
    public const string Ended = "Your sign in has changed. Reload the page and sign in again.";
    public const string TooMany = "Too many live connections are open for your account. Close other portal tabs, then reload this page.";

    // An invigilator may watch a session in a few tabs; nobody needs more than this at once.
    public const int MaxConnectionsPerPerson = 10;

    // The portal runs as one server process (see rate-limits-and-abuse.md), so a count in memory is complete.
    private static readonly ConcurrentDictionary<string, int> OpenConnections = new();
    private const string CountedKey = "counted";
    private const string SignInCheckKey = "signInCheck";
    private static readonly TimeSpan SignInCheckInterval = TimeSpan.FromSeconds(30);
    private sealed record SignInCheck(CancellationTokenSource Stop, Task Watch);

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
        var stop = CancellationTokenSource.CreateLinkedTokenSource(context.Context.ConnectionAborted);
        context.Context.Items[SignInCheckKey] = new SignInCheck(stop, WatchSignInAsync(context.Context, stop.Token));
    }

    public async Task OnDisconnectedAsync(HubLifetimeContext context, Exception? exception, Func<HubLifetimeContext, Exception?, Task> next)
    {
        if (context.Context.Items.TryGetValue(CountedKey, out var person) && person is string counted)
        {
            Release(counted);
        }

        if (context.Context.Items.TryGetValue(SignInCheckKey, out var check) && check is SignInCheck signInCheck)
        {
            using var stop = signInCheck.Stop;
            await stop.CancelAsync();
            await signInCheck.Watch;
        }

        await next(context, exception);
    }

    private async Task WatchSignInAsync(HubCallerContext caller, CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(SignInCheckInterval, clock);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var signIn = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
                if (await signIn.ValidateSecurityStampAsync(caller.User) is not null) { continue; }

                caller.Abort();
                return;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The socket has already closed.
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Live monitoring sign in could not be verified");
            caller.Abort();
        }
    }

    private static void Release(string person)
    {
        if (OpenConnections.AddOrUpdate(person, 0, (_, open) => open - 1) <= 0)
        {
            OpenConnections.TryRemove(new KeyValuePair<string, int>(person, 0));
        }
    }
}
