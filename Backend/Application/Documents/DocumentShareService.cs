using DocShare.Application.Abstractions;
using DocShare.Application.DTO;
using DocShare.Application.Exceptions;
using DocShare.Application.Pagination;
using DocShare.Application.Specifications;
using DocShare.Core.Domain.Documents;
using DocShare.Core.Domain.Entities;

namespace DocShare.Application.Documents;

/// <summary>Who a document is shared with. Only its owner can see or change this.</summary>
public sealed class DocumentShareService
{
    private readonly IDocumentRepository _documents;
    private readonly IUserRepository _users;
    private readonly DocumentReader _reader;
    private readonly DocumentLiveService _live;

    public DocumentShareService(IDocumentRepository documents, IUserRepository users, DocumentReader reader, DocumentLiveService live)
    {
        _documents = documents;
        _users = users;
        _reader = reader;
        _live = live;
    }

    public async Task<List<DocumentShareDto>> GetShares(Guid documentId, CancellationToken cancellationToken = default)
        => ToDtos(await _reader.GetToShare(documentId, cancellationToken));

    private static List<DocumentShareDto> ToDtos(Document document)
        => document.Shares
            .OrderBy(share => share.CreatedAt)
            .Select(share => new DocumentShareDto
            {
                User = new UserDto { Id = share.User.Id, FullName = share.User.FullName, Email = share.User.Email },
                Permission = share.Permission,
                SharedAt = share.CreatedAt
            })
            .ToList();

    /// <summary>Everyone but the owner, by name, for the share window. People who already have access come with their role.</summary>
    public async Task<PaginatedResponse<ShareUserOptionDto>> LookupUsers(
        Guid documentId, PaginationRequest? request, CancellationToken cancellationToken = default)
    {
        var document = await _reader.GetToShare(documentId, cancellationToken);
        var page = await _users.GetPaginatedListBySpec(
            new UserSpecification { SearchTerm = request?.SearchTerm, ExcludedId = document.OwnerId },
            request ?? new PaginationRequest(),
            user => new ShareUserOptionDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email
            },
            cancellationToken);

        foreach (var option in page.Items)
            option.Permission = document.Shares.FirstOrDefault(share => share.UserId == option.Id)?.Permission;
        return page;
    }

    /// <summary>Gives the user with this email access, as a viewer or an editor. Returns everyone the document is shared with.</summary>
    public async Task<List<DocumentShareDto>> Share(Guid documentId, ShareDocumentRequest request, CancellationToken cancellationToken = default)
    {
        var document = await _reader.GetToShare(documentId, cancellationToken);
        var user = await _users.GetBySpec(new UserSpecification { Email = request.Email }, cancellationToken)
            ?? throw EmailError("No account uses this email. Ask them to sign up first.");
        if (user.Id == document.OwnerId)
            throw EmailError("You already own this document.");

        var share = new DocumentShare
        {
            Id = Guid.NewGuid(),
            DocumentId = document.Id,
            UserId = user.Id,
            Permission = request.Permission
        };
        // The unique index decides, so sharing twice at the same moment can't add the person twice.
        if (!await _documents.TryAddShareAsync(share, cancellationToken))
            throw EmailError($"{user.FullName} already has access.");

        return await GetShares(documentId, cancellationToken);
    }

    /// <summary>Makes someone who already has access a viewer or an editor. Someone made a viewer stops editing at once.</summary>
    public async Task<List<DocumentShareDto>> ChangePermission(
        Guid documentId, Guid userId, ChangeSharePermissionRequest request, CancellationToken cancellationToken = default)
    {
        await _reader.GetToShare(documentId, cancellationToken);
        if (!await _documents.SetSharePermissionAsync(documentId, userId, request.Permission!.Value, cancellationToken))
            throw NotShared(userId);

        var document = await _reader.GetToShare(documentId, cancellationToken);
        await _live.ChangeAccess(documentId, userId, document.AccessOf(userId));
        return ToDtos(document);
    }

    public async Task<List<DocumentShareDto>> Unshare(Guid documentId, Guid userId, CancellationToken cancellationToken = default)
    {
        await _reader.GetToShare(documentId, cancellationToken);
        if (!await _documents.RemoveShareAsync(documentId, userId, cancellationToken))
            throw NotShared(userId);
        await _live.RemoveUser(documentId, userId);

        return await GetShares(documentId, cancellationToken);
    }

    private static NotFoundException NotShared(Guid userId)
        => new("This document isn't shared with that person.", showToast: true, key: userId);

    private static UserVisibleException EmailError(string message) => new(message, key: nameof(ShareDocumentRequest.Email));
}
