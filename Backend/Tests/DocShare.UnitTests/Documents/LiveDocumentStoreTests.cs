using DocShare.Application.DTO;
using DocShare.Infrastructure.Documents;

namespace DocShare.UnitTests.Documents;

public class LiveDocumentStoreTests
{
    private static readonly Guid Document = Guid.NewGuid();
    private static readonly LiveViewer Ava = new("ava-1", Guid.NewGuid(), "Ava");
    private static readonly LiveViewer AvasSecondTab = Ava with { ConnectionId = "ava-2" };
    private static readonly LiveViewer Ben = new("ben-1", Guid.NewGuid(), "Ben");

    private readonly LiveDocumentStore _store = new();

    public LiveDocumentStoreTests()
    {
        foreach (var viewer in new[] { Ava, AvasSecondTab, Ben })
            _store.Join(Document, viewer);
    }

    [Fact]
    public void OnlyOnePersonEdits_UntilTheyStop()
    {
        Assert.True(_store.TryStartEditing(Document, Ava.ConnectionId));
        Assert.False(_store.TryStartEditing(Document, Ben.ConnectionId));
        Assert.True(_store.IsEditedByAnother(Document, Ben.UserId));
        Assert.False(_store.IsEditedByAnother(Document, Ava.UserId));
        Assert.Null(_store.TryApplyChange(Document, Ben.ConnectionId, "t", "c"));
        Assert.False(_store.StopEditing(Document, Ben.ConnectionId));

        Assert.True(_store.StopEditing(Document, Ava.ConnectionId));
        Assert.True(_store.TryStartEditing(Document, Ben.ConnectionId));
    }

    [Fact]
    public void ThePersonEditing_CanCarryOnFromAnotherConnection()
    {
        _store.TryStartEditing(Document, Ava.ConnectionId);
        _store.TryApplyChange(Document, Ava.ConnectionId, "Title", "Text");

        Assert.True(_store.TryStartEditing(Document, AvasSecondTab.ConnectionId));

        Assert.Null(_store.TryApplyChange(Document, Ava.ConnectionId, "t", "old tab"));
        Assert.False(Assert.Single(_store.LeaveAll(Ava.ConnectionId)).WasEditing);
        Assert.Equal(AvasSecondTab, _store.Get(Document).Editor);
        Assert.Equal("Text", _store.Get(Document).UnsavedContent);
    }

    [Fact]
    public void LosingTheEditor_FreesTheDocument_AndDropsWhatWasNotSaved()
    {
        _store.TryStartEditing(Document, Ava.ConnectionId);
        var typed = _store.TryApplyChange(Document, Ava.ConnectionId, "Title", "Text")!;

        Assert.True(Assert.Single(_store.LeaveAll(Ava.ConnectionId)).WasEditing);

        var state = _store.Get(Document);
        Assert.Null(state.Editor);
        Assert.Null(state.UnsavedContent);
        Assert.True(state.Sequence > typed.Sequence);
    }

    [Fact]
    public void RemovingAUser_RemovesAllTheirConnections_AndOnlyTheirs()
    {
        _store.TryStartEditing(Document, AvasSecondTab.ConnectionId);

        var departures = _store.RemoveUser(Document, Ava.UserId);

        Assert.Equal(2, departures.Count);
        Assert.Equal(AvasSecondTab.ConnectionId, Assert.Single(departures, departure => departure.WasEditing).ConnectionId);
        Assert.Equal([Ben], _store.Get(Document).Viewers);
    }

    [Fact]
    public void EndingAUsersTurn_WorksForWhicheverTabTheyEditIn_AndOnlyTheirs()
    {
        _store.TryStartEditing(Document, AvasSecondTab.ConnectionId);

        Assert.False(_store.StopEditingBy(Document, Ben.UserId));
        Assert.True(_store.StopEditingBy(Document, Ava.UserId));

        Assert.Null(_store.Get(Document).Editor);
        Assert.Equal(3, _store.Get(Document).Viewers.Count);
    }

    [Fact]
    public void SomeoneWhoHasNotJoined_CannotEdit()
        => Assert.False(_store.TryStartEditing(Document, "unknown"));

    [Fact]
    public async Task WhenManyStartAtOnce_ExactlyOneWins()
    {
        var id = Guid.NewGuid();
        var viewers = Enumerable.Range(0, 50).Select(i => new LiveViewer($"c{i}", Guid.NewGuid(), $"User {i}")).ToList();
        viewers.ForEach(viewer => _store.Join(id, viewer));

        var results = await Task.WhenAll(viewers.Select(viewer => Task.Run(() => _store.TryStartEditing(id, viewer.ConnectionId))));

        Assert.Single(results, started => started);
    }
}
