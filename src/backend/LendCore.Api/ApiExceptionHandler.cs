using LendCore.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LendCore.Api;

public sealed class ApiExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title, code) = exception switch
        {
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Resource not found", "resource.not_found"),
            DrawdownValidationException => (StatusCodes.Status400BadRequest, "Validation failed", "drawdown.invalid"),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Concurrent update conflict", "concurrency.conflict"),
            InvalidOperationException => (StatusCodes.Status409Conflict, "Business rule conflict", "business_rule.conflict"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected server error", "server.error")
        };

        httpContext.Response.StatusCode = status;
        var details = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = exception.Message,
            Type = $"https://lendcore.example/problems/{code}"
        };
        details.Extensions["code"] = code;
        if (exception is DrawdownValidationException validation)
        {
            details.Extensions["errors"] = validation.Failures;
        }

        return await problemDetails.TryWriteAsync(new()
        {
            HttpContext = httpContext,
            ProblemDetails = details,
            Exception = exception
        });
    }
}

