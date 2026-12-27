using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace Scattered.Shared.Setup.API.Key;

public class ApiKeyMiddleware
{
    private readonly RequestDelegate _next;
   

    public ApiKeyMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context, IOptions<ApiKeyConfiguration> apiToken)
    {

        if (!context.Request.Headers.TryGetValue("apiKey", out StringValues apiKey))
            await Unauthorized(context, "The API Key is missing");
        else if (apiKey != apiToken.Value.Value)
            await Unauthorized(context, "The API Key is not valid");
        else
            await _next(context);
    }

    // Answer 401 here instead of throwing: an unhandled UnauthorizedAccessException became a 500 with the stack trace.
    // The body has the same shape as the ResultDto the APIs return.
    private static Task Unauthorized(HttpContext context, string message)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return context.Response.WriteAsJsonAsync(new
        {
            value = (object?)null,
            errors = new[] { new { message, errorCode = (string?)null } },
            success = false,
        });
    }
}