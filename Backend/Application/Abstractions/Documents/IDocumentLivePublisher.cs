using DocShare.Application.DTO;

namespace DocShare.Application.Abstractions;

/// <summary>Sends live updates to the browsers that have a document open.</summary>
public interface IDocumentLivePublisher
{
    Task AddToDocument(Guid documentId, string connectionId);
    Task RemoveFromDocument(Guid documentId, string connectionId);

    Task ViewersChanged(ViewersChangedDto payload);
    Task EditorChanged(EditorChangedDto payload);

    /// <summary>Goes to everyone but the person who typed it.</summary>
    Task ContentChanged(ContentChangedDto payload);
    Task DocumentSaved(DocumentSavedDto payload);
    Task AccessChanged(AccessChangedDto payload, IReadOnlyList<string> connectionIds);
    Task AccessRemoved(AccessRemovedDto payload, IReadOnlyList<string> connectionIds);
}
