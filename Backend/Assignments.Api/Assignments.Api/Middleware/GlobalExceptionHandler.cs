using System.Diagnostics;
using Assignments.Core.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Assignments.Api.Middleware;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        var requestPath = httpContext.Request.Path;
        var httpMethod = httpContext.Request.Method;

        if (exception is OperationCanceledException &&
            httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation(
                "Request was canceled by the client. TraceId: {TraceId}, RequestPath: {RequestPath}, " +
                "HttpMethod: {HttpMethod}",
                traceId,
                requestPath,
                httpMethod);

            httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return true;
        }

        var (statusCode, title, detail) = MapException(exception);

        LogException(exception, traceId, requestPath, httpMethod);

        httpContext.Response.StatusCode = statusCode;

        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = requestPath
            }
        });

        return true;
    }

    private void LogException(
        Exception exception,
        string traceId,
        PathString requestPath,
        string httpMethod)
    {
        switch (exception)
        {
            case BusinessValidationException:
                logger.LogInformation(
                    "Business validation failed. TraceId: {TraceId}, RequestPath: {RequestPath}, " +
                    "HttpMethod: {HttpMethod}",
                    traceId,
                    requestPath,
                    httpMethod);
                break;

            case NotFoundException:
                logger.LogInformation(
                    "Requested resource was not found. TraceId: {TraceId}, RequestPath: {RequestPath}, " +
                    "HttpMethod: {HttpMethod}",
                    traceId,
                    requestPath,
                    httpMethod);
                break;

            case DbUpdateConcurrencyException:
                logger.LogWarning(
                    "A database concurrency conflict occurred. TraceId: {TraceId}, " +
                    "RequestPath: {RequestPath}, HttpMethod: {HttpMethod}",
                    traceId,
                    requestPath,
                    httpMethod);
                break;

            default:
                logger.LogError(
                    exception,
                    "An unexpected exception occurred. TraceId: {TraceId}, RequestPath: {RequestPath}, " +
                    "HttpMethod: {HttpMethod}",
                    traceId,
                    requestPath,
                    httpMethod);
                break;
        }
    }

    private static (int StatusCode, string Title, string Detail) MapException(Exception exception)
    {
        return exception switch
        {
            BusinessValidationException =>
                (StatusCodes.Status400BadRequest, "Bad Request", exception.Message),
            NotFoundException =>
                (StatusCodes.Status404NotFound, "Not Found", exception.Message),
            DbUpdateConcurrencyException =>
                (StatusCodes.Status409Conflict, "Conflict",
                    "The resource was modified by another operation. Please retry."),
            _ =>
                (StatusCodes.Status500InternalServerError, "Internal Server Error",
                    "An unexpected error occurred. Please try again later.")
        };
    }
}
