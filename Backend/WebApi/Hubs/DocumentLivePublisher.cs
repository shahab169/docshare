using DocShare.Application.Abstractions;
using DocShare.Application.DTO;
using Microsoft.AspNetCore.SignalR;

namespace DocShare.WebApi.Hubs;

public sealed class DocumentLivePublisher : IDocumentLivePublisher
{
    private readonly IHubContext<DocumentHub> _hub;

    public DocumentLivePublisher(IHubContext<DocumentHub> hub)
    {
        _hub = hub;
    }

    public Task AddToDocument(Guid documentId, string connectionId)
        => _hub.Groups.AddToGroupAsync(connectionId, SignalRConstants.GetDocumentGroupName(documentId));

    public Task RemoveFromDocument(Guid documentId, string connectionId)
        => _hub.Groups.RemoveFromGroupAsync(connectionId, SignalRConstants.GetDocumentGroupName(documentId));

    public Task ViewersChanged(ViewersChangedDto payload) => Document(payload.DocumentId).SendAsync(SignalRConstants.ViewersChanged, payload);

    public Task EditorChanged(EditorChangedDto payload) => Document(payload.DocumentId).SendAsync(SignalRConstants.EditorChanged, payload);

    public Task ContentChanged(ContentChangedDto payload)
        => _hub.Clients
            .GroupExcept(SignalRConstants.GetDocumentGroupName(payload.DocumentId), payload.Editor.ConnectionId)
            .SendAsync(SignalRConstants.ContentChanged, payload);

    public Task DocumentSaved(DocumentSavedDto payload) => Document(payload.DocumentId).SendAsync(SignalRConstants.DocumentSaved, payload);

    public Task AccessChanged(AccessChangedDto payload, IReadOnlyList<string> connectionIds)
        => _hub.Clients.Clients(connectionIds).SendAsync(SignalRConstants.AccessChanged, payload);

    public Task AccessRemoved(AccessRemovedDto payload, IReadOnlyList<string> connectionIds)
        => _hub.Clients.Clients(connectionIds).SendAsync(SignalRConstants.AccessRemoved, payload);

    private IClientProxy Document(Guid documentId) => _hub.Clients.Group(SignalRConstants.GetDocumentGroupName(documentId));
}
