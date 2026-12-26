using DocShare.Core.Domain.Common;

namespace DocShare.Core.Domain.Entities;

public class Document : IEntity, ILogUpdated
{
    public const string DefaultTitle = "Untitled document";
    public const int TitleMaxLength = 200;

    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public User Owner { get; set; } = null!;
    public string Title { get; set; } = DefaultTitle;

    /// <summary>Sanitized HTML from the editor.</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>Goes up by one with every save or rename, so a save made from an old copy can be refused.</summary>
    public int Version { get; set; } = 1;

    public DateTime CreatedAt { get; set; }

    /// <summary>Null until the first change after the document was created.</summary>
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public List<DocumentShare> Shares { get; set; } = [];
}
