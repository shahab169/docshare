using System.Security.Claims;
using DocShare.Application.Abstractions;
using DocShare.Application.Common;
using DocShare.Application.Documents;
using DocShare.Application.DTO;
using DocShare.Application.Exceptions;
using DocShare.Application.Specifications;
using Microsoft.AspNetCore.SignalR;

namespace DocShare.WebApi.Hubs;

/// <summary>
/// What a browser can ask for while it has a document open. Saving stays with the API. Like every endpoint, it needs a
/// signed-in user: AuthMiddleware refuses the connection otherwise.
/// </summary>
public sealed class DocumentHub : Hub
{
    private readonly DocumentLiveService _live;
    private readonly ICurrentUser _currentUser;
    private readonly IUserRepository _users;

    public DocumentHub(DocumentLiveService live, ICurrentUser currentUser, IUserRepository users)
    {
        _live = live;
        _currentUser = currentUser;
        _users = users;
    }

    public async Task<LiveDocumentDto> JoinDocument(Guid documentId)
    {
        await PopulateCurrentUser();
        return await _live.Join(documentId, Context.ConnectionId, Context.ConnectionAborted);
    }

    public Task LeaveDocument(Guid documentId) => _live.Leave(documentId, Context.ConnectionId);

    /// <summary>Version is the one the caller has on screen.</summary>
    public async Task<StartEditingResultDto> StartEditing(Guid documentId, int version)
    {
        await PopulateCurrentUser();
        return await _live.StartEditing(documentId, Context.ConnectionId, version, Context.ConnectionAborted);
    }

    public Task SendChange(Guid documentId, LiveChange change) => _live.Change(documentId, Context.ConnectionId, change);

    /// <summary>Save first: what wasn't saved is dropped.</summary>
    public Task StopEditing(Guid documentId) => _live.StopEditing(documentId, Context.ConnectionId);

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await _live.Disconnect(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>AuthMiddleware only sees the request that opened the connection, and every call here gets its own services.</summary>
    private async Task PopulateCurrentUser()
    {
        var user = Guid.TryParse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? await _users.GetBySpec(new UserSpecification { Id = userId }, Context.ConnectionAborted)
            : null;
        if (user == null)
            throw new UnauthorizedException();

        _currentUser.Populate(user.Id, user.FullName, user.Email);
    }
}
