using System.Security.Claims;
using DocShare.Application.Exceptions;
using DocShare.WebApi.ApiHelpers;
using DocShare.WebApi.Helpers;
using Serilog;

namespace DocShare.WebApi.Middlewares;

public class GlobalExceptionHandlerMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        // The browser went away; there is nobody to answer.
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            await HandleExceptionAsync(context, exception);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception) => exception switch
    {
        AuthException authException => WriteErrorAsync(
            context,
            StatusCodes.Status401Unauthorized,
            new ErrorObject(authException.Message, authException.Title, "AuthException", false)),

        ModelValidationException validationEx => WriteErrorsAsync(
            context,
            StatusCodes.Status400BadRequest,
            validationEx.Errors
                .Select((error, index) => new ErrorObject(error, "Validation Failed", "ModelValidationException", false,
                    validationEx.Keys.ElementAtOrDefault(index)))
                .ToList()),

        NotFoundException notFoundEx => WriteErrorAsync(
            context,
            StatusCodes.Status404NotFound,
            new ErrorObject(notFoundEx.Message, "Not Found", "NotFoundException", notFoundEx.ShowToast, notFoundEx.Key)),

        UnauthorizedException unauthorizedEx => WriteErrorAsync(
            context,
            StatusCodes.Status401Unauthorized,
            new ErrorObject(unauthorizedEx.Message, "Unauthorized", "UnauthorizedException", false)),

        ForbiddenException forbiddenEx => WriteErrorAsync(
            context,
            StatusCodes.Status403Forbidden,
            new ErrorObject(forbiddenEx.Message, "Permission denied", "ForbiddenException", false)),

        ConflictException conflictEx => WriteErrorAsync(
            context,
            StatusCodes.Status409Conflict,
            new ErrorObject(conflictEx.Message, "Not saved", "ConflictException", false)),

        UserVisibleException userVisibleEx => WriteErrorAsync(
            context,
            StatusCodes.Status400BadRequest,
            new ErrorObject(userVisibleEx.Message, "Request Failed", "UserVisibleException", userVisibleEx.ShowToast && userVisibleEx.Key is null, userVisibleEx.Key)),

        // Such as a request larger than the server accepts.
        BadHttpRequestException badRequestEx => WriteErrorAsync(
            context,
            badRequestEx.StatusCode,
            new ErrorObject("The request couldn't be read. Check what was sent.", "Request Failed", "BadRequest")),

        _ when DatabaseFailure.IsTemporary(exception) => WriteBusyErrorAsync(context, exception),

        _ => WriteUnhandledErrorAsync(context, exception)
    };

    private static Task WriteBusyErrorAsync(HttpContext context, Exception exception)
    {
        Log.Warning("The database didn't answer. Method: {Method}, Path: {Path}, Reason: {Reason}",
            context.Request.Method, context.Request.Path.Value, exception.GetBaseException().Message);
        return WriteErrorAsync(
            context,
            StatusCodes.Status503ServiceUnavailable,
            new ErrorObject(DatabaseFailure.BusyMessage, "Try again", "DatabaseBusy"));
    }

    private static Task WriteUnhandledErrorAsync(HttpContext context, Exception exception)
    {
        var traceId = TraceIdHelper.GetTraceId(context);
        Log.Error(exception,
            "Unhandled exception. TraceId: {TraceId}, Method: {Method}, Path: {Path}, UserId: {UserId}",
            traceId,
            context.Request.Method,
            context.Request.Path.Value,
            context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous");

        return WriteErrorAsync(
            context,
            StatusCodes.Status500InternalServerError,
            new ErrorObject("An unexpected error occurred.", "Something went wrong", "UnhandledException", key: traceId));
    }

    private static Task WriteErrorAsync(HttpContext context, int statusCode, ErrorObject error)
        => WriteErrorsAsync(context, statusCode, [error]);

    private static Task WriteErrorsAsync(HttpContext context, int statusCode, List<ErrorObject> errors)
    {
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsJsonAsync(new ApiResponseObject(errors));
    }
}
