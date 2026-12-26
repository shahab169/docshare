using DocShare.Core.Domain.Documents;
using DocShare.Core.Domain.Entities;

namespace DocShare.UnitTests.Documents;

public class DocumentAccessRulesTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Editor = Guid.NewGuid();
    private static readonly Guid Viewer = Guid.NewGuid();

    private static readonly Document Document = new()
    {
        OwnerId = Owner,
        Shares =
        [
            new DocumentShare { UserId = Editor, Permission = SharePermission.Edit },
            new DocumentShare { UserId = Viewer, Permission = SharePermission.View }
        ]
    };

    [Fact]
    public void TheOwner_CanEditAndShare() => Check(Owner, DocumentAccess.Owner, canEdit: true, canShare: true);

    [Fact]
    public void AnEditor_CanEdit_ButNotShare() => Check(Editor, DocumentAccess.Edit, canEdit: true, canShare: false);

    [Fact]
    public void AViewer_CanDoNeither() => Check(Viewer, DocumentAccess.View, canEdit: false, canShare: false);

    [Fact]
    public void AnyoneElse_HasNoAccess() => Check(Guid.NewGuid(), DocumentAccess.None, canEdit: false, canShare: false);

    private static void Check(Guid userId, DocumentAccess expected, bool canEdit, bool canShare)
    {
        var access = Document.AccessOf(userId);

        Assert.Equal(expected, access);
        Assert.Equal(canEdit, access.CanEdit());
        Assert.Equal(canShare, access.CanShare());
    }
}
