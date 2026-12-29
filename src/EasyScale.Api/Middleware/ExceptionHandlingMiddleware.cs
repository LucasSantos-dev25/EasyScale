using System.Text.Json;
using EasyScale.Api.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EasyScale.Api.Middleware;

public sealed partial class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client disconnected before the response was produced.
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                LogExceptionAfterResponseStarted(
                    logger,
                    exception,
                    context.Request.Method,
                    context.Request.Path.Value ?? "/");
                throw;
            }

            await WriteProblemDetailsAsync(context, exception);
        }
    }

    private async Task WriteProblemDetailsAsync(HttpContext context, Exception exception)
    {
        var problemDetails = MapException(context, exception);
        var statusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            LogRequestError(
                logger,
                exception,
                context.Request.Method,
                context.Request.Path.Value ?? "/",
                statusCode);
        }
        else
        {
            LogRequestWarning(
                logger,
                context.Request.Method,
                context.Request.Path.Value ?? "/",
                statusCode,
                problemDetails.Title);
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        await JsonSerializer.SerializeAsync(
            context.Response.Body,
            problemDetails,
            problemDetails.GetType(),
            options: null,
            cancellationToken: context.RequestAborted);
    }

    private static ProblemDetails MapException(HttpContext context, Exception exception)
    {
        if (exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(error => JsonNamingPolicy.CamelCase.ConvertName(
                    string.IsNullOrWhiteSpace(error.PropertyName) ? "request" : error.PropertyName))
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).Distinct().ToArray());

            var validationProblem = new ValidationProblemDetails(errors)
            {
                Type = GetTypeLink(StatusCodes.Status400BadRequest),
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred.",
                Detail = "See the errors property for details.",
                Instance = context.Request.Path.Value,
            };
            validationProblem.Extensions["traceId"] = context.TraceIdentifier;

            return validationProblem;
        }

        var (status, title, detail) = exception switch
        {
            NotFoundException => (
                StatusCodes.Status404NotFound,
                "Resource not found",
                exception.Message),
            ConflictException => (
                StatusCodes.Status409Conflict,
                "Conflict",
                exception.Message),
            ForbiddenException => (
                StatusCodes.Status403Forbidden,
                "Forbidden",
                exception.Message),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } => (
                StatusCodes.Status409Conflict,
                "Conflict",
                "A record with the same unique values already exists."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } => (
                StatusCodes.Status409Conflict,
                "Conflict",
                "The operation conflicts with related records."),
            BadHttpRequestException badRequestException => (
                badRequestException.StatusCode,
                "Bad request",
                "The request could not be processed."),
            _ => (
                StatusCodes.Status500InternalServerError,
                "An unexpected error occurred",
                "An unexpected error occurred while processing the request."),
        };

        var problemDetails = new ProblemDetails
        {
            Type = GetTypeLink(status),
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path.Value,
        };
        problemDetails.Extensions["traceId"] = context.TraceIdentifier;

        return problemDetails;
    }

    private static string GetTypeLink(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "https://tools.ietf.org/html/rfc9110#section-15.5.1",
        StatusCodes.Status403Forbidden => "https://tools.ietf.org/html/rfc9110#section-15.5.4",
        StatusCodes.Status404NotFound => "https://tools.ietf.org/html/rfc9110#section-15.5.5",
        StatusCodes.Status409Conflict => "https://tools.ietf.org/html/rfc9110#section-15.5.10",
        _ => "https://tools.ietf.org/html/rfc9110#section-15.6.1",
    };

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "An exception occurred after the response started for {Method} {Path}.")]
    private static partial void LogExceptionAfterResponseStarted(
        ILogger logger,
        Exception exception,
        string method,
        string path);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Request {Method} {Path} failed with status {StatusCode}.")]
    private static partial void LogRequestError(
        ILogger logger,
        Exception exception,
        string method,
        string path,
        int statusCode);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Request {Method} {Path} failed with status {StatusCode}: {Title}")]
    private static partial void LogRequestWarning(
        ILogger logger,
        string method,
        string path,
        int statusCode,
        string? title);
}
