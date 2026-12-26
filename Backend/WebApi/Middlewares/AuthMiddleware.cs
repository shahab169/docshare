using System.Security.Claims;
using DocShare.Application.Abstractions;
using DocShare.Application.Common;
using DocShare.Application.DTO;
using DocShare.Application.Specifications;
using DocShare.WebApi.ApiHelpers;
using Microsoft.AspNetCore.Authorization;

namespace DocShare.WebApi.Middlewares;

/// <summary>Every endpoint needs a signed-in user unless it is marked [AllowAnonymous]. Fills <see cref="ICurrentUser"/>.</summary>
public class AuthMiddleware(RequestDelegate next)
{
    private static readonly string[] PublicRoutes = ["/health", "/openapi", "/scalar"];

    public async Task InvokeAsync(HttpContext context, ICurrentUser currentUser, IUserRepository users)
    {
        if (PublicRoutes.Any(route => context.Request.Path.StartsWithSegments(route)))
        {
            await next(context);
            return;
        }

        var endpoint = context.GetEndpoint();
        if (endpoint == null)
        {
            await WriteError(context, "The requested API endpoint does not exist.", StatusCodes.Status404NotFound, "404 Not Found");
            return;
        }

        if (endpoint.Metadata.GetMetadata<IAllowAnonymous>() != null)
        {
            await next(context);
            return;
        }

        // UseAuthentication has already checked the token's signature and expiry.
        var user = Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? await users.GetBySpec(
                new UserSpecification { Id = userId },
                entity => new UserDto { Id = entity.Id, FullName = entity.FullName, Email = entity.Email },
                context.RequestAborted)
            : null;
        if (user == null)
        {
            await WriteError(context, "Sign in to continue.", StatusCodes.Status401Unauthorized, "401 Unauthorized");
            return;
        }

        currentUser.Populate(user.Id, user.FullName, user.Email);
        await next(context);
    }

    private static Task WriteError(HttpContext context, string message, int statusCode, string title)
    {
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsJsonAsync(new ApiResponseObject(new ErrorObject(message, title)));
    }
}
