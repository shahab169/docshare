using DocShare.Core.Domain.Entities;

namespace DocShare.Application.Abstractions;

public interface IDocumentRepository : IGenericRepository<Document>
{
    /// <summary>Adds the share; false, saving nothing, when that user already has access.</summary>
    Task<bool> TryAddShareAsync(DocumentShare share, CancellationToken cancellationToken = default);

    /// <summary>False when the document is not shared with that user.</summary>
    Task<bool> SetSharePermissionAsync(
        Guid documentId, Guid userId, SharePermission permission, CancellationToken cancellationToken = default);

    /// <summary>False when the document was not shared with that user.</summary>
    Task<bool> RemoveShareAsync(Guid documentId, Guid userId, CancellationToken cancellationToken = default);
}
