using System.Net;
using DocShare.Infrastructure.Persistence;
using DocShare.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DocShare.IntegrationTests.Documents;

/// <summary>Who can open, change and share a document.</summary>
[Collection(ApiCollection.Name)]
public class DocumentAccessTests(DocShareApiFactory factory)
{
    [Fact]
    public async Task AStranger_CanNeitherOpenNorChangeNorShareADocument_AndItStaysAsItWas()
    {
        var owner = await TestUser.SignUpAsync(factory, "Owner");
        var stranger = await TestUser.SignUpAsync(factory, "Stranger");
        var id = await owner.CreateDocumentAsync("Private", "<p>Secret</p>");

        await (await stranger.OpenAsync(id)).ErrorAsync(HttpStatusCode.NotFound);
        await (await stranger.SaveAsync(id, "Hacked", "<p>x</p>")).ErrorAsync(HttpStatusCode.NotFound);
        await (await stranger.RenameAsync(id, "Hacked")).ErrorAsync(HttpStatusCode.NotFound);
        await (await stranger.ShareAsync(id, stranger.Email)).ErrorAsync(HttpStatusCode.NotFound);
        await (await stranger.Client.GetAsync($"/api/documents/{id}/shares")).ErrorAsync(HttpStatusCode.NotFound);

        Assert.DoesNotContain(id, await stranger.ListAsync("list"));
        Assert.DoesNotContain(id, await stranger.ListAsync("shared/list"));
        var document = await (await owner.OpenAsync(id)).DataAsync();
        Assert.Equal("Private", document.GetProperty("title").GetString());
        Assert.Equal("<p>Secret</p>", document.GetProperty("content").GetString());
    }

    [Fact]
    public async Task ASharedDocument_CanBeEditedByTheOtherPerson_AndIsListedApartFromTheirOwn()
    {
        var owner = await TestUser.SignUpAsync(factory, "Owner");
        var friend = await TestUser.SignUpAsync(factory, "Friend");
        var shared = await owner.CreateDocumentAsync();
        var own = await friend.CreateDocumentAsync();

        // The email is matched whatever its letter case.
        await (await owner.ShareAsync(shared, friend.Email.ToUpperInvariant())).DataAsync();
        var opened = await (await friend.OpenAsync(shared)).DataAsync();
        await (await friend.SaveAsync(shared, "Plan v2", "<h2>Changed</h2>")).DataAsync();

        Assert.Equal("Edit", opened.GetProperty("access").GetString());
        Assert.Equal([own], await friend.ListAsync("list"));
        Assert.Equal([shared], await friend.ListAsync("shared/list"));
        Assert.Equal([shared], await owner.ListAsync("list"));
        Assert.Empty(await owner.ListAsync("shared/list"));
        var reopened = await (await owner.OpenAsync(shared)).DataAsync();
        Assert.Equal("Owner", reopened.GetProperty("access").GetString());
        Assert.Equal("Plan v2", reopened.GetProperty("title").GetString());
        Assert.Equal("<h2>Changed</h2>", reopened.GetProperty("content").GetString());
    }

    [Fact]
    public async Task OnlyTheOwner_ManagesSharing()
    {
        var owner = await TestUser.SignUpAsync(factory, "Owner");
        var friend = await TestUser.SignUpAsync(factory, "Friend");
        var third = await TestUser.SignUpAsync(factory, "Third");
        var id = await owner.CreateDocumentAsync();
        await (await owner.ShareAsync(id, friend.Email)).DataAsync();

        await (await friend.ShareAsync(id, third.Email)).ErrorAsync(HttpStatusCode.Forbidden);
        await (await friend.UnshareAsync(id, friend.Id)).ErrorAsync(HttpStatusCode.Forbidden);

        await (await third.OpenAsync(id)).ErrorAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RemovingSomeone_EndsTheirAccess()
    {
        var owner = await TestUser.SignUpAsync(factory, "Owner");
        var friend = await TestUser.SignUpAsync(factory, "Friend");
        var id = await owner.CreateDocumentAsync();
        await (await owner.ShareAsync(id, friend.Email)).DataAsync();

        var left = await (await owner.UnshareAsync(id, friend.Id)).DataAsync();

        Assert.Equal(0, left.GetArrayLength());
        await (await friend.OpenAsync(id)).ErrorAsync(HttpStatusCode.NotFound);
        await (await owner.UnshareAsync(id, friend.Id)).ErrorAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SomeoneWithViewAccess_CanOpenButNotChange()
    {
        var owner = await TestUser.SignUpAsync(factory, "Owner");
        var viewer = await TestUser.SignUpAsync(factory, "Viewer");
        var id = await owner.CreateDocumentAsync();

        var shares = await (await owner.ShareAsync(id, viewer.Email, "View")).DataAsync();
        var opened = await (await viewer.OpenAsync(id)).DataAsync();

        Assert.Equal("View", Assert.Single(shares.EnumerateArray()).GetProperty("permission").GetString());
        Assert.Equal("View", opened.GetProperty("access").GetString());
        await (await viewer.SaveAsync(id, "x", "x")).ErrorAsync(HttpStatusCode.Forbidden);
        await (await viewer.RenameAsync(id, "x")).ErrorAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task TheOwner_CanChangeSomeonesRole_BothWays()
    {
        var owner = await TestUser.SignUpAsync(factory, "Owner");
        var friend = await TestUser.SignUpAsync(factory, "Friend");
        var other = await TestUser.SignUpAsync(factory, "Other");
        var id = await owner.CreateDocumentAsync();
        await (await owner.ShareAsync(id, friend.Email, "View")).DataAsync();
        await (await owner.ShareAsync(id, other.Email, "View")).DataAsync();

        await (await owner.ChangePermissionAsync(id, friend.Id, "Edit")).DataAsync();
        await (await friend.SaveAsync(id, "By a friend", "<p>x</p>")).DataAsync();
        await (await other.SaveAsync(id, "x", "x")).ErrorAsync(HttpStatusCode.Forbidden);

        var shares = await (await owner.ChangePermissionAsync(id, friend.Id, "View")).DataAsync();
        await (await friend.SaveAsync(id, "x", "x")).ErrorAsync(HttpStatusCode.Forbidden);

        Assert.All(shares.EnumerateArray(), share => Assert.Equal("View", share.GetProperty("permission").GetString()));
        Assert.Equal("By a friend", (await (await owner.OpenAsync(id)).DataAsync()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task ARole_IsOnlyChangedByTheOwner_ForSomeoneWithAccess_AndToARealRole()
    {
        var owner = await TestUser.SignUpAsync(factory, "Owner");
        var viewer = await TestUser.SignUpAsync(factory, "Viewer");
        var editor = await TestUser.SignUpAsync(factory, "Editor");
        var stranger = await TestUser.SignUpAsync(factory, "Stranger");
        var id = await owner.CreateDocumentAsync();
        await (await owner.ShareAsync(id, viewer.Email, "View")).DataAsync();
        await (await owner.ShareAsync(id, editor.Email)).DataAsync();

        await (await viewer.ChangePermissionAsync(id, viewer.Id, "Edit")).ErrorAsync(HttpStatusCode.Forbidden);
        await (await editor.ChangePermissionAsync(id, viewer.Id, "Edit")).ErrorAsync(HttpStatusCode.Forbidden);
        await (await stranger.ChangePermissionAsync(id, viewer.Id, "Edit")).ErrorAsync(HttpStatusCode.NotFound);
        await (await owner.ChangePermissionAsync(id, stranger.Id, "Edit")).ErrorAsync(HttpStatusCode.NotFound);
        // Whoever created the document stays its owner.
        await (await owner.ChangePermissionAsync(id, owner.Id, "View")).ErrorAsync(HttpStatusCode.NotFound);
        foreach (var role in new object?[] { null, "Boss", 7 })
            await (await owner.ChangePermissionAsync(id, viewer.Id, role)).ErrorAsync(HttpStatusCode.BadRequest);
        await (await owner.ShareAsync(id, stranger.Email, "Boss")).ErrorAsync(HttpStatusCode.BadRequest);

        Assert.Equal("View", (await (await viewer.OpenAsync(id)).DataAsync()).GetProperty("access").GetString());
        await (await stranger.OpenAsync(id)).ErrorAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Sharing_IsRefused_WithYourself_WithAnUnknownEmail_AndTwice()
    {
        var owner = await TestUser.SignUpAsync(factory, "Owner");
        var friend = await TestUser.SignUpAsync(factory, "Friend");
        var id = await owner.CreateDocumentAsync();
        await (await owner.ShareAsync(id, friend.Email)).DataAsync();

        foreach (var email in new[] { owner.Email, "nobody@tests.local", friend.Email, "not-an-email" })
            Assert.Equal("Email", (await (await owner.ShareAsync(id, email)).ErrorAsync(HttpStatusCode.BadRequest)).GetProperty("key").GetString());

        var shares = await (await owner.Client.GetAsync($"/api/documents/{id}/shares")).DataAsync();
        Assert.Equal(friend.Id, Assert.Single(shares.EnumerateArray()).GetProperty("user").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task TheUserLookup_FindsPeopleByPartOfANameOrEmail_AndShowsWhoAlreadyHasAccess()
    {
        var family = $"Zq{Guid.NewGuid():N}"[..12];
        var owner = await TestUser.SignUpAsync(factory, $"Owner-{family}");
        var friend = await TestUser.SignUpAsync(factory, $"Friend-{family}");
        var other = await TestUser.SignUpAsync(factory, $"Other-{family}");
        var id = await owner.CreateDocumentAsync();
        await (await owner.ShareAsync(id, friend.Email, "View")).DataAsync();

        // The owner matches too, but is left out.
        var byName = await (await owner.LookupUsersAsync(id, $" {family.ToUpperInvariant()}\0 ")).DataAsync();
        var byEmail = await (await owner.LookupUsersAsync(id, other.Email[..^6])).DataAsync();
        var noMatch = await (await owner.LookupUsersAsync(id, "%%")).DataAsync();

        Assert.Equal([(friend.Id, true, "View"), (other.Id, false, null)], byName.GetProperty("items").EnumerateArray()
            .Select(user => (user.GetProperty("id").GetGuid(), user.GetProperty("hasAccess").GetBoolean(),
                user.TryGetProperty("permission", out var permission) ? permission.GetString() : null)));
        Assert.Equal(other.Email, Assert.Single(byEmail.GetProperty("items").EnumerateArray()).GetProperty("email").GetString());
        Assert.Equal(0, noMatch.GetProperty("totalItems").GetInt32());
    }

    [Fact]
    public async Task TheUserLookup_WithoutASearch_ListsEveryoneElse_PageByPage()
    {
        var owner = await TestUser.SignUpAsync(factory, "Owner");
        var others = new[] { await TestUser.SignUpAsync(factory, "One"), await TestUser.SignUpAsync(factory, "Two") };
        var id = await owner.CreateDocumentAsync();

        var found = new List<Guid>();
        int pages, total, page = 1;
        do
        {
            var data = await (await owner.LookupUsersAsync(id, pageNumber: page, pageSize: 5)).DataAsync();
            found.AddRange(data.GetProperty("items").EnumerateArray().Select(user => user.GetProperty("id").GetGuid()));
            pages = data.GetProperty("totalPages").GetInt32();
            total = data.GetProperty("totalItems").GetInt32();
        }
        while (page++ < pages);

        Assert.Equal(total, found.Distinct().Count());
        Assert.Equal(total, found.Count);
        Assert.All(others, other => Assert.Contains(other.Id, found));
        Assert.DoesNotContain(owner.Id, found);
        await (await owner.Client.PostAsync($"/api/documents/{id}/shares/lookup", null)).DataAsync();
    }

    [Fact]
    public async Task TheUserLookup_IsOnlyForTheOwner()
    {
        var owner = await TestUser.SignUpAsync(factory, "Owner");
        var friend = await TestUser.SignUpAsync(factory, "Friend");
        var stranger = await TestUser.SignUpAsync(factory, "Stranger");
        var id = await owner.CreateDocumentAsync();
        await (await owner.ShareAsync(id, friend.Email)).DataAsync();

        await (await friend.LookupUsersAsync(id)).ErrorAsync(HttpStatusCode.Forbidden);
        await (await stranger.LookupUsersAsync(id)).ErrorAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task WithoutSigningIn_NothingIsReachable()
    {
        var client = factory.CreateClient();

        await (await client.GetAsync($"/api/documents/{Guid.NewGuid()}")).ErrorAsync(HttpStatusCode.Unauthorized);
        await (await client.GetAsync("/api/me")).ErrorAsync(HttpStatusCode.Unauthorized);
        client.DefaultRequestHeaders.Authorization = new("Bearer", "not-a-token");
        await (await client.GetAsync("/api/me")).ErrorAsync(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Database_MatchesTheModel()
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        Assert.False(context.Database.HasPendingModelChanges(), "The EF model has changes that no migration covers.");
    }
}
