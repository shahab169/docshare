using System.Linq.Expressions;
using DocShare.Application.Abstractions;
using DocShare.Application.DTO;
using DocShare.Application.Exceptions;
using DocShare.Application.Pagination;
using DocShare.Application.Specifications;
using DocShare.Core.Domain.Documents;
using DocShare.Core.Domain.Entities;

namespace DocShare.Application.Documents;

public sealed class DocumentService
{
    private static readonly Expression<Func<Document, DocumentListItemDto>> ToListItem = document => new DocumentListItemDto
    {
        Id = document.Id,
        Title = document.Title,
        Owner = new UserDto { Id = document.Owner.Id, FullName = document.Owner.FullName, Email = document.Owner.Email },
        SharedWithCount = document.Shares.Count,
        CreatedAt = document.CreatedAt,
        UpdatedAt = document.UpdatedAt ?? document.CreatedAt
    };

    private readonly IDocumentRepository _documents;
    private readonly DocumentReader _reader;
    private readonly IDocumentHtmlConverter _html;
    private readonly ILiveDocumentStore _live;
    private readonly IDocumentLivePublisher _publisher;

    public DocumentService(
        IDocumentRepository documents,
        DocumentReader reader,
        IDocumentHtmlConverter html,
        ILiveDocumentStore live,
        IDocumentLivePublisher publisher)
    {
        _documents = documents;
        _reader = reader;
        _html = html;
        _live = live;
        _publisher = publisher;
    }

    public Task<PaginatedResponse<DocumentListItemDto>> GetOwned(PaginationRequest? request, CancellationToken cancellationToken = default)
        => GetList(new DocumentSpecification { OwnerId = _reader.UserId }, request, cancellationToken);

    public Task<PaginatedResponse<DocumentListItemDto>> GetSharedWithMe(PaginationRequest? request, CancellationToken cancellationToken = default)
        => GetList(new DocumentSpecification { SharedWithUserId = _reader.UserId }, request, cancellationToken);

    public async Task<DocumentDetailsDto> Get(Guid id, CancellationToken cancellationToken = default)
        => ToDetails(await _reader.GetToView(id, cancellationToken));

    public Task<DocumentDetailsDto> Create(CreateDocumentRequest request, CancellationToken cancellationToken = default)
        => Add(TitleOrDefault(request.Title), _html.Sanitize(request.Content ?? string.Empty), cancellationToken);

    /// <summary>Turns a .txt or .md file into a new document named after the file.</summary>
    public async Task<DocumentDetailsDto> Upload(UploadedFile? file, CancellationToken cancellationToken = default)
    {
        var extension = DocumentFileRules.Check(file);
        var text = await DocumentFileRules.ReadTextAsync(file!, cancellationToken);
        var content = extension == DocumentFileRules.MarkdownExtension ? _html.FromMarkdown(text) : _html.FromPlainText(text);
        return await Add(DocumentFileRules.TitleFrom(file!.FileName), content, cancellationToken);
    }

    public async Task<DocumentDetailsDto> Save(Guid id, SaveDocumentRequest request, CancellationToken cancellationToken = default)
    {
        var document = await _reader.GetToEdit(id, cancellationToken);
        if (request.BaseVersion != null && request.BaseVersion != document.Version)
            throw new ConflictException(ConflictException.OutdatedMessage);

        document.Title = TitleOrDefault(request.Title);
        document.Content = _html.Sanitize(request.Content ?? string.Empty);
        return await SaveChanges(document, cancellationToken);
    }

    public async Task<DocumentDetailsDto> Rename(Guid id, RenameDocumentRequest request, CancellationToken cancellationToken = default)
    {
        var document = await _reader.GetToEdit(id, cancellationToken);
        document.Title = request.Title.Trim();
        return await SaveChanges(document, cancellationToken);
    }

    private async Task<DocumentDetailsDto> SaveChanges(Document document, CancellationToken cancellationToken)
    {
        // Nothing was written yet, so refusing here leaves the document as it was.
        if (_live.IsEditedByAnother(document.Id, _reader.UserId))
            throw new ConflictException("Someone else is editing this document. Try again when they are done.");

        document.Version++;
        await _documents.Save(cancellationToken);
        await _publisher.DocumentSaved(new DocumentSavedDto
        {
            DocumentId = document.Id,
            Title = document.Title,
            Content = document.Content,
            Version = document.Version,
            UpdatedAt = document.UpdatedAt ?? document.CreatedAt
        });
        return ToDetails(document);
    }

    private async Task<DocumentDetailsDto> Add(string title, string content, CancellationToken cancellationToken)
    {
        var document = new Document { Id = Guid.NewGuid(), OwnerId = _reader.UserId, Title = title, Content = content };
        await _documents.Add(document, cancellationToken);
        return await Get(document.Id, cancellationToken);
    }

    private Task<PaginatedResponse<DocumentListItemDto>> GetList(
        DocumentSpecification specification, PaginationRequest? request, CancellationToken cancellationToken)
    {
        request ??= new PaginationRequest();
        specification.SearchTerm = request.SearchTerm;
        specification.SortBy = request.SortBy;
        specification.SortDescending = !string.Equals(request.SortMode, "asc", StringComparison.OrdinalIgnoreCase);
        return _documents.GetPaginatedListBySpec(specification, request, ToListItem, cancellationToken);
    }

    internal DocumentDetailsDto ToDetails(Document document) => new()
    {
        Id = document.Id,
        Title = document.Title,
        Content = document.Content,
        Owner = new UserDto { Id = document.Owner.Id, FullName = document.Owner.FullName, Email = document.Owner.Email },
        Access = document.AccessOf(_reader.UserId),
        Version = document.Version,
        CreatedAt = document.CreatedAt,
        UpdatedAt = document.UpdatedAt ?? document.CreatedAt
    };

    private static string TitleOrDefault(string? title)
        => string.IsNullOrWhiteSpace(title) ? Document.DefaultTitle : title.Trim();
}
