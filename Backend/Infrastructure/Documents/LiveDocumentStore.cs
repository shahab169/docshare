using DocShare.Application.Abstractions;
using DocShare.Application.DTO;

namespace DocShare.Infrastructure.Documents;

/// <summary>One lock guards everything: each call only touches a few small lists.</summary>
public sealed class LiveDocumentStore : ILiveDocumentStore
{
    private sealed class Entry
    {
        public List<LiveViewer> Viewers { get; } = [];
        public LiveViewer? Editor { get; set; }
        public string? Title { get; set; }
        public string? Content { get; set; }
        public long Sequence { get; set; }

        public LiveState Copy() => new([.. Viewers], Editor, Title, Content, Sequence);
    }

    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Entry> _documents = [];

    public void Join(Guid documentId, LiveViewer viewer)
    {
        lock (_lock)
        {
            if (!_documents.TryGetValue(documentId, out var entry))
                _documents[documentId] = entry = new Entry();
            if (Find(entry, viewer.ConnectionId) == null)
                entry.Viewers.Add(viewer);
        }
    }

    public LiveDeparture? Leave(Guid documentId, string connectionId)
    {
        lock (_lock)
            return Remove(documentId, connectionId);
    }

    public IReadOnlyList<LiveDeparture> LeaveAll(string connectionId)
    {
        lock (_lock)
            return _documents.Keys.ToList()
                .Select(documentId => Remove(documentId, connectionId))
                .OfType<LiveDeparture>()
                .ToList();
    }

    public IReadOnlyList<LiveDeparture> RemoveUser(Guid documentId, Guid userId)
    {
        lock (_lock)
        {
            if (!_documents.TryGetValue(documentId, out var entry))
                return [];

            return entry.Viewers.Where(viewer => viewer.UserId == userId).ToList()
                .Select(viewer => Remove(documentId, viewer.ConnectionId))
                .OfType<LiveDeparture>()
                .ToList();
        }
    }

    public LiveState Get(Guid documentId)
    {
        lock (_lock)
            return _documents.TryGetValue(documentId, out var entry) ? entry.Copy() : LiveState.Empty;
    }

    public bool TryStartEditing(Guid documentId, string connectionId)
    {
        lock (_lock)
        {
            if (!_documents.TryGetValue(documentId, out var entry) || Find(entry, connectionId) is not { } viewer)
                return false;
            if (entry.Editor != null && entry.Editor.UserId != viewer.UserId)
                return false;

            entry.Editor = viewer;
            entry.Sequence++;
            return true;
        }
    }

    public bool StopEditing(Guid documentId, string connectionId)
    {
        lock (_lock)
        {
            if (!_documents.TryGetValue(documentId, out var entry) || entry.Editor?.ConnectionId != connectionId)
                return false;

            EndEditing(entry);
            return true;
        }
    }

    public bool StopEditingBy(Guid documentId, Guid userId)
    {
        lock (_lock)
        {
            if (!_documents.TryGetValue(documentId, out var entry) || entry.Editor?.UserId != userId)
                return false;

            EndEditing(entry);
            return true;
        }
    }

    public LiveState? TryApplyChange(Guid documentId, string connectionId, string title, string content)
    {
        lock (_lock)
        {
            if (!_documents.TryGetValue(documentId, out var entry) || entry.Editor?.ConnectionId != connectionId)
                return null;

            entry.Title = title;
            entry.Content = content;
            entry.Sequence++;
            return entry.Copy();
        }
    }

    public bool IsEditedByAnother(Guid documentId, Guid userId)
    {
        lock (_lock)
            return _documents.TryGetValue(documentId, out var entry) && entry.Editor != null && entry.Editor.UserId != userId;
    }

    #region Private helpers

    // Only call these while holding the lock.

    private LiveDeparture? Remove(Guid documentId, string connectionId)
    {
        if (!_documents.TryGetValue(documentId, out var entry) || Find(entry, connectionId) is not { } viewer)
            return null;

        entry.Viewers.Remove(viewer);
        var wasEditing = entry.Editor?.ConnectionId == connectionId;
        if (wasEditing)
            EndEditing(entry);
        if (entry.Viewers.Count == 0)
            _documents.Remove(documentId);
        return new LiveDeparture(documentId, connectionId, wasEditing);
    }

    /// <summary>What wasn't saved is dropped; viewers go back to the saved text.</summary>
    private static void EndEditing(Entry entry)
    {
        entry.Editor = null;
        entry.Title = null;
        entry.Content = null;
        entry.Sequence++;
    }

    private static LiveViewer? Find(Entry entry, string connectionId)
        => entry.Viewers.Find(viewer => viewer.ConnectionId == connectionId);

    #endregion
}
