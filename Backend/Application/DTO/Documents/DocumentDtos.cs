using DocShare.Core.Domain.Documents;
using DocShare.Core.Domain.Entities;

namespace DocShare.Application.DTO;

/// <summary>A row in "My documents" or "Shared with me".</summary>
public sealed class DocumentListItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public UserDto Owner { get; set; } = new();
    public int SharedWithCount { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>The last change, or when it was created if it was never changed.</summary>
    public DateTime UpdatedAt { get; set; }
}

public sealed class DocumentDetailsDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public UserDto Owner { get; set; } = new();

    /// <summary>What the caller may do: Owner, Edit or View.</summary>
    public DocumentAccess Access { get; set; }

    /// <summary>Send it back as BaseVersion when saving.</summary>
    public int Version { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class CreateDocumentRequest
{
    /// <summary>Blank means "Untitled document".</summary>
    public string? Title { get; set; }
    public string? Content { get; set; }
}

public sealed class SaveDocumentRequest
{
    public string Title { get; set; } = string.Empty;

    /// <summary>Required, so a request that forgets it can't empty the document. Send "" to clear it.</summary>
    public string? Content { get; set; }

    /// <summary>The version the changes were made to. The save is refused when the document has changed since. Left out, that isn't checked.</summary>
    public int? BaseVersion { get; set; }
}

public sealed class RenameDocumentRequest
{
    public string Title { get; set; } = string.Empty;
}

/// <summary>A file picked in the browser, without tying this layer to the web framework.</summary>
public sealed record UploadedFile(string FileName, long Length, Stream Content);

public sealed class ShareDocumentRequest
{
    public string Email { get; set; } = string.Empty;

    /// <summary>View or Edit. Left out, it is Edit.</summary>
    public SharePermission Permission { get; set; } = SharePermission.Edit;
}

public sealed class ChangeSharePermissionRequest
{
    /// <summary>Required: View or Edit.</summary>
    public SharePermission? Permission { get; set; }
}

/// <summary>Someone the document can be, or already is, shared with.</summary>
public sealed class ShareUserOptionDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    /// <summary>The document is already shared with them, so there is nothing to share.</summary>
    public bool HasAccess => Permission != null;

    /// <summary>The role they have now. Null without access.</summary>
    public SharePermission? Permission { get; set; }
}

public sealed class DocumentShareDto
{
    public UserDto User { get; set; } = new();
    public SharePermission Permission { get; set; }
    public DateTime SharedAt { get; set; }
}
