using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace EmployeeManagementAdvance.Filters;

public class GlobalExceptionFilter : IExceptionFilter
{
    private readonly ILogger<GlobalExceptionFilter> _logger;

    public GlobalExceptionFilter(
        ILogger<GlobalExceptionFilter> logger)
    {
        _logger = logger;
    }

    public void OnException(ExceptionContext context)
    {
        _logger.LogError(
            context.Exception,
            "Unhandled application exception. Path: {Path}",
            context.HttpContext.Request.Path);

        if (context.HttpContext.Request.Headers["X-Requested-With"]
            == "XMLHttpRequest")
        {
            context.Result = new JsonResult(new
            {
                success = false,
                message = "An unexpected error occurred."
            })
            {
                StatusCode = 500
            };
        }
        else
        {
            context.Result =
                new RedirectToActionResult(
                    "Error",
                    "Home",
                    null);
        }

        context.ExceptionHandled = true;
    }
}