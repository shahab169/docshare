using DocShare.Application.Documents;
using DocShare.Application.DTO;
using DocShare.Application.Pagination;
using Microsoft.AspNetCore.Mvc;

namespace DocShare.WebApi.Controllers;

/// <summary>Who a document is shared with. Every action is for the owner only.</summary>
[Route("api/documents/{documentId:guid}/shares")]
public class DocumentSharesController : BaseController
{
    private readonly DocumentShareService _shares;

    public DocumentSharesController(DocumentShareService shares)
    {
        _shares = shares;
    }

    [HttpGet]
    public Task<List<DocumentShareDto>> List(Guid documentId, CancellationToken cancellationToken)
        => _shares.GetShares(documentId, cancellationToken);

    /// <summary>The people to choose from in the share window.</summary>
    [HttpPost("lookup")]
    public Task<PaginatedResponse<ShareUserOptionDto>> Lookup(
        Guid documentId, [FromBody] PaginationRequest? request, CancellationToken cancellationToken)
        => _shares.LookupUsers(documentId, request, cancellationToken);

    [HttpPost]
    public Task<List<DocumentShareDto>> Share(Guid documentId, [FromBody] ShareDocumentRequest request, CancellationToken cancellationToken)
        => _shares.Share(documentId, request, cancellationToken);

    /// <summary>Makes someone who already has access a viewer or an editor.</summary>
    [HttpPut("{userId:guid}")]
    public Task<List<DocumentShareDto>> ChangePermission(
        Guid documentId, Guid userId, [FromBody] ChangeSharePermissionRequest request, CancellationToken cancellationToken)
        => _shares.ChangePermission(documentId, userId, request, cancellationToken);

    [HttpDelete("{userId:guid}")]
    public Task<List<DocumentShareDto>> Unshare(Guid documentId, Guid userId, CancellationToken cancellationToken)
        => _shares.Unshare(documentId, userId, cancellationToken);
}
