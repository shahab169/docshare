using DocShare.Core.Domain.Documents;

namespace DocShare.Application.DTO;

/// <summary>Someone who has a document open. ConnectionId tells two tabs of the same person apart.</summary>
public sealed record LiveViewer(string ConnectionId, Guid UserId, string FullName);

/// <summary>The whole title and content as they are on the editor's screen, saved or not.</summary>
public sealed record LiveChange(string? Title, string? Content);

/// <summary>What someone gets when they join a document.</summary>
public sealed class LiveDocumentDto
{
    /// <summary>The caller's own connection, to recognise themselves in Editor.</summary>
    public string ConnectionId { get; set; } = string.Empty;

    /// <summary>Title and Content include what the editor typed but hasn't saved yet.</summary>
    public DocumentDetailsDto Document { get; set; } = new();
    public LiveViewer? Editor { get; set; }
    public IReadOnlyList<LiveViewer> Viewers { get; set; } = [];

    /// <summary>Ignore any EditorChanged or ContentChanged that isn't above this.</summary>
    public long Sequence { get; set; }
}

public sealed class StartEditingResultDto
{
    public bool Started { get; set; }

    /// <summary>Who is editing now. When Started is false and this is empty, the caller's copy is outdated: reload it.</summary>
    public LiveViewer? Editor { get; set; }

    /// <summary>The version that is saved now.</summary>
    public int Version { get; set; }
}

public sealed class ViewersChangedDto
{
    public Guid DocumentId { get; set; }
    public IReadOnlyList<LiveViewer> Viewers { get; set; } = [];
}

public sealed class EditorChangedDto
{
    public Guid DocumentId { get; set; }

    /// <summary>Empty when nobody is editing any more.</summary>
    public LiveViewer? Editor { get; set; }
    public long Sequence { get; set; }
}

public sealed class ContentChangedDto
{
    public Guid DocumentId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public LiveViewer Editor { get; set; } = null!;
    public long Sequence { get; set; }
}

public sealed class DocumentSavedDto
{
    public Guid DocumentId { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>The saved text, so a viewer's page can show it without loading the document again.</summary>
    public string Content { get; set; } = string.Empty;
    public int Version { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Sent only to the person whose role the owner changed.</summary>
public sealed class AccessChangedDto
{
    public Guid DocumentId { get; set; }
    public DocumentAccess Access { get; set; }
}

public sealed class AccessRemovedDto
{
    public Guid DocumentId { get; set; }
}
