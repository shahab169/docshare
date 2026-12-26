using DocShare.Core.Domain.Common;

namespace DocShare.Core.Domain.Entities;

/// <summary>Gives one user access to a document they do not own.</summary>
public class DocumentShare : IEntity
{
    public Guid Id { get; set; }
    public Guid DocumentId { get; set; }
    public Document Document { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public SharePermission Permission { get; set; } = SharePermission.Edit;
    public DateTime CreatedAt { get; set; }
}

/// <summary>The role the owner gives someone: a viewer or an editor. DocumentAccessRules says what each may do.</summary>
public enum SharePermission
{
    View,
    Edit
}
