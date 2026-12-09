using MediCare.Services.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.ExceptionHandling;

/// <summary>Turns NotFound/Forbidden/BadRequest exceptions thrown by services into proper HTTP responses.</summary>
public class ServiceExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not ServiceException ex) return false;

        context.Response.StatusCode = ex.StatusCode;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = ex.StatusCode,
            Title = ex.Message
        }, ct);
        return true;
    }
}
