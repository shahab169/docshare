using DocShare.Core.Domain.Entities;

namespace DocShare.Core.Domain.Documents;

/// <summary>What a user may do with a document. Each level includes the ones before it.</summary>
public enum DocumentAccess
{
    None,
    View,
    Edit,
    Owner
}

/// <summary>The access rules, in one place. The document's shares must be loaded.</summary>
public static class DocumentAccessRules
{
    public static DocumentAccess AccessOf(this Document document, Guid userId)
    {
        if (document.OwnerId == userId)
            return DocumentAccess.Owner;

        return document.Shares.FirstOrDefault(share => share.UserId == userId)?.Permission switch
        {
            SharePermission.Edit => DocumentAccess.Edit,
            SharePermission.View => DocumentAccess.View,
            _ => DocumentAccess.None
        };
    }

    public static bool CanEdit(this DocumentAccess access) => access >= DocumentAccess.Edit;

    /// <summary>Only the owner decides who else gets in.</summary>
    public static bool CanShare(this DocumentAccess access) => access == DocumentAccess.Owner;
}
