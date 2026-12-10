using MediCare.Services.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace MediCare.Web.Security;
public sealed class ApiServiceExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        int status = context.Exception switch
        {
            ForbiddenException => 403, NotFoundException => 404, BadRequestException => 400, _ => 0
        };
        if (status == 0) return;
        var title = status switch { 403 => "Access denied.", 404 => "Resource not found.", _ => "Invalid request." };
        context.HttpContext.Response.Headers["Cache-Control"] = "no-store";
        context.Result = new ObjectResult(new ProblemDetails { Status = status, Title = title }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}
