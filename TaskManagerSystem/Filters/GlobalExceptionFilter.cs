using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;
using TaskManagerSystem.Common;

namespace TaskManagerSystem.Filters;

public class GlobalExceptionFilter : IExceptionFilter
{
    private readonly ILogger<GlobalExceptionFilter> _logger;

    public GlobalExceptionFilter(ILogger<GlobalExceptionFilter> logger)
    {
        _logger = logger;
    }

    public void OnException(ExceptionContext context)
    {
        var exception = context.Exception;
        var httpContext = context.HttpContext;
        var request = httpContext.Request;

        var userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["UserId"] = userId ?? "Anonymous",
            ["RequestPath"] = request.Path,
            ["RequestMethod"] = request.Method,
            ["ExceptionType"] = exception.GetType().Name
        }))
        {
            _logger.LogError(
                exception,
                "全局异常捕获 - 路径: {RequestPath}, 方法: {RequestMethod}, 用户: {UserId}",
                request.Path,
                request.Method,
                userId ?? "Anonymous");
        }

        var result = new ObjectResult(ApiResponse.Error(exception.Message, 500))
        {
            StatusCode = 500
        };

        context.Result = result;
        context.ExceptionHandled = true;
    }
}
