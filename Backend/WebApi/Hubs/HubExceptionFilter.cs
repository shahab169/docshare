using DocShare.Application.Exceptions;
using DocShare.WebApi.Helpers;
using Microsoft.AspNetCore.SignalR;
using Serilog;

namespace DocShare.WebApi.Hubs;

/// <summary>GlobalExceptionHandlerMiddleware for hub calls: messages meant for the user reach the browser, anything else is logged.</summary>
public sealed class HubExceptionFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext context, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        try
        {
            return await next(context);
        }
        catch (Exception exception) when (exception is NotFoundException or ForbiddenException or UnauthorizedException
            or ConflictException or UserVisibleException)
        {
            throw new HubException(exception.Message);
        }
        // The browser went away; there is nobody to answer.
        catch (OperationCanceledException) when (context.Context.ConnectionAborted.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception exception) when (DatabaseFailure.IsTemporary(exception))
        {
            Log.Warning("The database didn't answer in {Hub}.{Method}. Reason: {Reason}",
                context.Hub.GetType().Name, context.HubMethodName, exception.GetBaseException().Message);
            throw new HubException(DatabaseFailure.BusyMessage);
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Unhandled exception in {Hub}.{Method}. UserId: {UserId}",
                context.Hub.GetType().Name, context.HubMethodName, context.Context.UserIdentifier ?? "anonymous");
            throw new HubException("An unexpected error occurred.");
        }
    }
}
