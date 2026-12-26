using DocShare.Application.DTO;

namespace DocShare.Application.Abstractions;

/// <summary>
/// Who has which document open, who is editing it, and what they typed but haven't saved. Kept in memory, so it works for
/// one server; several would need a shared store such as Redis.
/// </summary>
public interface ILiveDocumentStore
{
    void Join(Guid documentId, LiveViewer viewer);

    /// <summary>Null when the connection didn't have the document open.</summary>
    LiveDeparture? Leave(Guid documentId, string connectionId);

    /// <summary>Removes a connection from every document it had open.</summary>
    IReadOnlyList<LiveDeparture> LeaveAll(string connectionId);

    /// <summary>Removes every connection of a user from one document.</summary>
    IReadOnlyList<LiveDeparture> RemoveUser(Guid documentId, Guid userId);

    /// <summary>Empty when nobody has the document open.</summary>
    LiveState Get(Guid documentId);

    /// <summary>One person edits at a time. The same person may move their editing to another tab or a new connection.</summary>
    bool TryStartEditing(Guid documentId, string connectionId);

    /// <summary>False when this connection wasn't the one editing.</summary>
    bool StopEditing(Guid documentId, string connectionId);

    /// <summary>Ends this user's editing, whichever connection it is on. False when they weren't editing.</summary>
    bool StopEditingBy(Guid documentId, Guid userId);

    /// <summary>Remembers the latest text. Null when this connection isn't the one editing.</summary>
    LiveState? TryApplyChange(Guid documentId, string connectionId, string title, string content);

    bool IsEditedByAnother(Guid documentId, Guid userId);
}

public sealed record LiveDeparture(Guid DocumentId, string ConnectionId, bool WasEditing);

/// <summary>A copy of a document's live state. UnsavedTitle and UnsavedContent are null until the editor types.</summary>
public sealed record LiveState(
    IReadOnlyList<LiveViewer> Viewers, LiveViewer? Editor, string? UnsavedTitle, string? UnsavedContent, long Sequence)
{
    public static readonly LiveState Empty = new([], null, null, null, 0);
}
