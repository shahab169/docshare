using DocShare.Application.Abstractions;
using DocShare.Application.Common;
using DocShare.Application.Exceptions;
using DocShare.Application.Specifications;
using DocShare.Core.Domain.Documents;
using DocShare.Core.Domain.Entities;

namespace DocShare.Application.Documents;

/// <summary>Loads a document only when the signed-in user has the access asked for. Every single-document use case goes through it.</summary>
public sealed class DocumentReader
{
    private readonly IDocumentRepository _documents;
    private readonly ICurrentUser _currentUser;

    public DocumentReader(IDocumentRepository documents, ICurrentUser currentUser)
    {
        _documents = documents;
        _currentUser = currentUser;
    }

    public Guid UserId => _currentUser.UserId ?? throw new UnauthorizedException();

    public Task<Document> GetToView(Guid id, CancellationToken cancellationToken = default)
        => Get(id, _ => true, string.Empty, track: false, cancellationToken);

    /// <summary>Tracked, so changes to it can be saved, unless told otherwise.</summary>
    public Task<Document> GetToEdit(Guid id, CancellationToken cancellationToken = default, bool track = true)
        => Get(id, access => access.CanEdit(), "You can view this document but not change it.", track, cancellationToken);

    public Task<Document> GetToShare(Guid id, CancellationToken cancellationToken = default)
        => Get(id, access => access.CanShare(), "Only the owner can manage who this document is shared with.", track: false, cancellationToken);

    private async Task<Document> Get(
        Guid id, Func<DocumentAccess, bool> isAllowed, string refusal, bool track, CancellationToken cancellationToken)
    {
        var document = await _documents.GetBySpec(
            new DocumentSpecification { Id = id, IncludePeople = true, AsNoTracking = !track }, cancellationToken);
        var access = document?.AccessOf(UserId) ?? DocumentAccess.None;

        // The same answer for "no such document" and "not yours", so ids can't be probed.
        if (document == null || access == DocumentAccess.None)
            throw new NotFoundException("This document doesn't exist or isn't shared with you.", showToast: true, key: id);
        if (!isAllowed(access))
            throw new ForbiddenException(refusal);

        return document;
    }
}
