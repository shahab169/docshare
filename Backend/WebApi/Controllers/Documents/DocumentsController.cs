using DocShare.Application.Documents;
using DocShare.Application.DTO;
using DocShare.Application.Pagination;
using Microsoft.AspNetCore.Mvc;

namespace DocShare.WebApi.Controllers;

[Route("api/documents")]
public class DocumentsController : BaseController
{
    private readonly DocumentService _documents;

    public DocumentsController(DocumentService documents)
    {
        _documents = documents;
    }

    /// <summary>"My documents".</summary>
    [HttpPost("list")]
    public Task<PaginatedResponse<DocumentListItemDto>> List([FromBody] PaginationRequest? request, CancellationToken cancellationToken)
        => _documents.GetOwned(request, cancellationToken);

    /// <summary>"Shared with me".</summary>
    [HttpPost("shared/list")]
    public Task<PaginatedResponse<DocumentListItemDto>> SharedList([FromBody] PaginationRequest? request, CancellationToken cancellationToken)
        => _documents.GetSharedWithMe(request, cancellationToken);

    [HttpGet("{id:guid}")]
    public Task<DocumentDetailsDto> Get(Guid id, CancellationToken cancellationToken)
        => _documents.Get(id, cancellationToken);

    [HttpPost]
    public Task<DocumentDetailsDto> Create([FromBody] CreateDocumentRequest request, CancellationToken cancellationToken)
        => _documents.Create(request, cancellationToken);

    /// <summary>Saves the title and content together.</summary>
    [HttpPut("{id:guid}")]
    public Task<DocumentDetailsDto> Save(Guid id, [FromBody] SaveDocumentRequest request, CancellationToken cancellationToken)
        => _documents.Save(id, request, cancellationToken);

    [HttpPut("{id:guid}/title")]
    public Task<DocumentDetailsDto> Rename(Guid id, [FromBody] RenameDocumentRequest request, CancellationToken cancellationToken)
        => _documents.Rename(id, request, cancellationToken);

    /// <summary>Turns a .txt or .md file (form field "file", up to 1 MB) into a new document.</summary>
    [HttpPost("upload")]
    public async Task<DocumentDetailsDto> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        await using var content = file?.OpenReadStream();
        return await _documents.Upload(
            file == null ? null : new UploadedFile(file.FileName, file.Length, content!), cancellationToken);
    }
}
