using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AucaExamPortal.Web.Api;

public sealed class ApiAntiforgeryFilter(IAntiforgery antiforgery) : IEndpointFilter, IAsyncAuthorizationFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var problem = await ValidateAsync(context.HttpContext);
        return problem is null ? await next(context) : Results.Problem(problem);
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var problem = await ValidateAsync(context.HttpContext);
        if (problem is not null)
        {
            context.Result = new ObjectResult(problem) { StatusCode = problem.Status };
        }
    }

    private async Task<ProblemDetails?> ValidateAsync(HttpContext context)
    {
        if (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method) || HttpMethods.IsOptions(context.Request.Method))
        {
            return null;
        }

        try
        {
            await antiforgery.ValidateRequestAsync(context);
            return null;
        }
        catch (AntiforgeryValidationException)
        {
            return new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Reload the form before saving.",
                Detail = "The request verification token is missing or no longer valid. Reload the page and try again.",
                Extensions = { ["code"] = "request.csrf_invalid", ["traceId"] = context.TraceIdentifier },
            };
        }
    }
}
