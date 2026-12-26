using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocShare.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.SignalR;

namespace DocShare.IntegrationTests.Documents;

/// <summary>Following a document over SignalR while one person edits it.</summary>
[Collection(ApiCollection.Name)]
public class LiveUpdatesTests(DocShareApiFactory factory)
{
    [Fact]
    public async Task WhatSomeoneTypes_ReachesTheViewers_ButIsOnlySavedByTheApi()
    {
        var (owner, friend, id) = await SharedDocumentAsync();
        await using var typist = await LiveConnection.OpenAsync(factory, owner);
        await using var viewer = await LiveConnection.OpenAsync(factory, friend);
        await typist.JoinAsync(id);
        await viewer.JoinAsync(id);

        Assert.True((await typist.StartEditingAsync(id, 1)).GetProperty("started").GetBoolean());
        await typist.SendChangeAsync(id, "Plan B", "<p>Hello all</p><script>alert(1)</script>");

        Assert.Equal(owner.Id, (await viewer.NextAsync("EditorChanged")).GetProperty("editor").GetProperty("userId").GetGuid());
        var change = await viewer.NextAsync("ContentChanged");
        Assert.Equal("Plan B", change.GetProperty("title").GetString());
        Assert.Equal("<p>Hello all</p>", change.GetProperty("content").GetString());
        Assert.Equal("<p>Hello</p>", (await (await friend.OpenAsync(id)).DataAsync()).GetProperty("content").GetString());

        var saved = await (await SaveAsync(owner, id, "<p>Hello all</p>", 1)).DataAsync();

        Assert.Equal(2, saved.GetProperty("version").GetInt32());
        var announced = await viewer.NextAsync("DocumentSaved");
        Assert.Equal(2, announced.GetProperty("version").GetInt32());
        Assert.Equal("<p>Hello all</p>", announced.GetProperty("content").GetString());
        Assert.Equal("<p>Hello all</p>", (await (await friend.OpenAsync(id)).DataAsync()).GetProperty("content").GetString());
        Assert.Equal(0, typist.Waiting("ContentChanged"));
    }

    [Fact]
    public async Task WhileOnePersonEdits_TheOtherCanNeitherTypeNorSaveNorRename_UntilTheyStop()
    {
        var (owner, friend, id) = await SharedDocumentAsync();
        await using var first = await LiveConnection.OpenAsync(factory, owner);
        await using var second = await LiveConnection.OpenAsync(factory, friend);
        await first.JoinAsync(id);
        await second.JoinAsync(id);
        await first.StartEditingAsync(id, 1);

        var refused = await second.StartEditingAsync(id, 1);

        Assert.False(refused.GetProperty("started").GetBoolean());
        Assert.Equal(owner.Id, refused.GetProperty("editor").GetProperty("userId").GetGuid());
        await Assert.ThrowsAsync<HubException>(() => second.SendChangeAsync(id, "x", "x"));
        await (await SaveAsync(friend, id, "<p>x</p>", 1)).ErrorAsync(HttpStatusCode.Conflict);
        await (await friend.RenameAsync(id, "x")).ErrorAsync(HttpStatusCode.Conflict);

        await first.StopEditingAsync(id);
        Assert.NotEqual(JsonValueKind.Null, (await second.NextAsync("EditorChanged")).GetProperty("editor").ValueKind);
        Assert.Equal(JsonValueKind.Null, (await second.NextAsync("EditorChanged")).GetProperty("editor").ValueKind);
        Assert.True((await second.StartEditingAsync(id, 1)).GetProperty("started").GetBoolean());
    }

    [Fact]
    public async Task ALateJoiner_SeesWhatIsNotSavedYet()
    {
        var (owner, friend, id) = await SharedDocumentAsync();
        await using var typist = await LiveConnection.OpenAsync(factory, owner);
        await typist.JoinAsync(id);
        await typist.StartEditingAsync(id, 1);
        await typist.SendChangeAsync(id, "Draft", "<p>Not saved</p>");

        await using var late = await LiveConnection.OpenAsync(factory, friend);
        var joined = await late.JoinAsync(id);

        Assert.Equal("Draft", joined.GetProperty("document").GetProperty("title").GetString());
        Assert.Equal("<p>Not saved</p>", joined.GetProperty("document").GetProperty("content").GetString());
        Assert.Equal("Edit", joined.GetProperty("document").GetProperty("access").GetString());
        Assert.Equal(owner.Id, joined.GetProperty("editor").GetProperty("userId").GetGuid());
        Assert.Equal(2, joined.GetProperty("viewers").GetArrayLength());
    }

    [Fact]
    public async Task WhenTheEditorDisconnects_TheOthersAreTold_AndCanEditTheSavedText()
    {
        var (owner, friend, id) = await SharedDocumentAsync();
        var typist = await LiveConnection.OpenAsync(factory, owner);
        await using var viewer = await LiveConnection.OpenAsync(factory, friend);
        await typist.JoinAsync(id);
        await viewer.JoinAsync(id);
        await typist.StartEditingAsync(id, 1);
        await typist.SendChangeAsync(id, "Lost", "<p>Lost</p>");
        await viewer.NextAsync("EditorChanged");

        await typist.DisposeAsync();

        Assert.Equal(JsonValueKind.Null, (await viewer.NextAsync("EditorChanged")).GetProperty("editor").ValueKind);
        Assert.Equal("<p>Hello</p>", (await viewer.JoinAsync(id)).GetProperty("document").GetProperty("content").GetString());
        Assert.True((await viewer.StartEditingAsync(id, 1)).GetProperty("started").GetBoolean());
    }

    [Fact]
    public async Task RemovingAccess_CutsOffTheLiveText_EvenWhileTheyEdit()
    {
        var (owner, friend, id) = await SharedDocumentAsync();
        await using var mine = await LiveConnection.OpenAsync(factory, owner);
        await using var theirs = await LiveConnection.OpenAsync(factory, friend);
        await mine.JoinAsync(id);
        await theirs.JoinAsync(id);
        await theirs.StartEditingAsync(id, 1);

        await (await owner.UnshareAsync(id, friend.Id)).DataAsync();

        Assert.Equal(id, (await theirs.NextAsync("AccessRemoved")).GetProperty("documentId").GetGuid());
        await Assert.ThrowsAsync<HubException>(() => theirs.SendChangeAsync(id, "x", "x"));
        await Assert.ThrowsAsync<HubException>(() => theirs.JoinAsync(id));
        Assert.True((await mine.StartEditingAsync(id, 1)).GetProperty("started").GetBoolean());
        await mine.SendChangeAsync(id, "Private", "<p>Private</p>");
        // An answered call proves that anything sent before it has arrived.
        await theirs.LeaveAsync(id);
        Assert.Equal(0, theirs.Waiting("ContentChanged"));
    }

    [Fact]
    public async Task MakingTheEditorAViewer_EndsTheirTurnAtOnce_ButTheyKeepFollowing_UntilTheyMayEditAgain()
    {
        var (owner, friend, id) = await SharedDocumentAsync();
        await using var mine = await LiveConnection.OpenAsync(factory, owner);
        await using var theirs = await LiveConnection.OpenAsync(factory, friend);
        await mine.JoinAsync(id);
        await theirs.JoinAsync(id);
        await theirs.StartEditingAsync(id, 1);
        await mine.NextAsync("EditorChanged");

        await (await owner.ChangePermissionAsync(id, friend.Id, "View")).DataAsync();

        Assert.Equal("View", (await theirs.NextAsync("AccessChanged")).GetProperty("access").GetString());
        Assert.Equal(JsonValueKind.Null, (await mine.NextAsync("EditorChanged")).GetProperty("editor").ValueKind);
        await Assert.ThrowsAsync<HubException>(() => theirs.SendChangeAsync(id, "x", "x"));
        await Assert.ThrowsAsync<HubException>(() => theirs.StartEditingAsync(id, 1));
        await (await SaveAsync(friend, id, "<p>x</p>", 1)).ErrorAsync(HttpStatusCode.Forbidden);

        Assert.True((await mine.StartEditingAsync(id, 1)).GetProperty("started").GetBoolean());
        await mine.SendChangeAsync(id, "Plan", "<p>Still visible</p>");
        Assert.Equal("<p>Still visible</p>", (await theirs.NextAsync("ContentChanged")).GetProperty("content").GetString());
        await mine.StopEditingAsync(id);

        await (await owner.ChangePermissionAsync(id, friend.Id, "Edit")).DataAsync();
        Assert.Equal("Edit", (await theirs.NextAsync("AccessChanged")).GetProperty("access").GetString());
        Assert.True((await theirs.StartEditingAsync(id, 1)).GetProperty("started").GetBoolean());
        Assert.Equal(0, mine.Waiting("AccessChanged"));
    }

    [Fact]
    public async Task WithoutAccess_OrWithViewAccess_NobodyGetsFurtherThanAllowed()
    {
        var (owner, _, id) = await SharedDocumentAsync();
        var stranger = await TestUser.SignUpAsync(factory, "Stranger");
        var reader = await TestUser.SignUpAsync(factory, "Reader");
        await (await owner.ShareAsync(id, reader.Email, "View")).DataAsync();
        await using var strangers = await LiveConnection.OpenAsync(factory, stranger);
        await using var readers = await LiveConnection.OpenAsync(factory, reader);

        Assert.Contains("isn't shared with you", (await Assert.ThrowsAsync<HubException>(() => strangers.JoinAsync(id))).Message);
        await Assert.ThrowsAsync<HubException>(() => strangers.StartEditingAsync(id, 1));
        Assert.Equal("View", (await readers.JoinAsync(id)).GetProperty("document").GetProperty("access").GetString());
        await Assert.ThrowsAsync<HubException>(() => readers.StartEditingAsync(id, 1));
    }

    [Fact]
    public async Task AnOutdatedCopy_CanNeitherBeSavedNorEdited()
    {
        var (owner, friend, id) = await SharedDocumentAsync();
        await (await SaveAsync(owner, id, "<p>Newer</p>", 1)).DataAsync();
        await using var connection = await LiveConnection.OpenAsync(factory, friend);
        await connection.JoinAsync(id);

        var error = await (await SaveAsync(friend, id, "<p>Older</p>", 1)).ErrorAsync(HttpStatusCode.Conflict);
        var start = await connection.StartEditingAsync(id, 1);

        Assert.Contains("changed since you opened it", error.GetProperty("message").GetString());
        Assert.False(start.GetProperty("started").GetBoolean());
        Assert.Equal(2, start.GetProperty("version").GetInt32());
        Assert.Equal("<p>Newer</p>", (await (await owner.OpenAsync(id)).DataAsync()).GetProperty("content").GetString());
    }

    [Fact]
    public async Task OfManySavesFromTheSameVersion_OnlyOneGoesThrough()
    {
        var owner = await TestUser.SignUpAsync(factory, "Owner");
        var id = await owner.CreateDocumentAsync();

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => SaveAsync(owner, id, $"<p>{i}</p>", 1)));

        Assert.Single(answers, answer => answer.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, answers.Count(answer => answer.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task ALongDocument_FitsInALiveChange_AndOneThatIsTooLongIsRefused()
    {
        var (owner, friend, id) = await SharedDocumentAsync();
        await using var typist = await LiveConnection.OpenAsync(factory, owner);
        await using var viewer = await LiveConnection.OpenAsync(factory, friend);
        await typist.JoinAsync(id);
        await viewer.JoinAsync(id);
        await typist.StartEditingAsync(id, 1);
        var text = $"<p>{new string('\u0639', 900_000)}</p>";

        await typist.SendChangeAsync(id, "Long", text);

        Assert.Equal(text, (await viewer.NextAsync("ContentChanged")).GetProperty("content").GetString());
        await Assert.ThrowsAsync<HubException>(() => typist.SendChangeAsync(id, "Long", new string('x', 1_000_001)));
    }

    [Fact]
    public async Task TheTokenInTheAddress_OnlyWorksForTheHub()
    {
        var user = await TestUser.SignUpAsync(factory, "Writer");
        var token = user.Client.DefaultRequestHeaders.Authorization!.Parameter;
        var client = factory.CreateClient();

        using var hub = await client.PostAsync($"/documentHub/negotiate?negotiateVersion=1&access_token={token}", null);

        Assert.Equal(HttpStatusCode.OK, hub.StatusCode);
        await (await client.PostAsync("/documentHub/negotiate?negotiateVersion=1", null)).ErrorAsync(HttpStatusCode.Unauthorized);
        await (await client.GetAsync($"/api/me?access_token={token}")).ErrorAsync(HttpStatusCode.Unauthorized);
    }

    private async Task<(TestUser Owner, TestUser Friend, Guid Id)> SharedDocumentAsync()
    {
        var owner = await TestUser.SignUpAsync(factory, "Owner");
        var friend = await TestUser.SignUpAsync(factory, "Friend");
        var id = await owner.CreateDocumentAsync();
        await (await owner.ShareAsync(id, friend.Email)).DataAsync();
        return (owner, friend, id);
    }

    private static Task<HttpResponseMessage> SaveAsync(TestUser user, Guid id, string content, int baseVersion)
        => user.Client.PutAsJsonAsync($"/api/documents/{id}", new { title = "Plan", content, baseVersion });
}
