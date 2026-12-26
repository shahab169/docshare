using System.Net;
using System.Net.Http.Json;
using System.Text;
using DocShare.IntegrationTests.Infrastructure;

namespace DocShare.IntegrationTests.Documents;

/// <summary>Creating, saving and uploading.</summary>
[Collection(ApiCollection.Name)]
public class DocumentTests(DocShareApiFactory factory)
{
    [Fact]
    public async Task ANewDocument_GetsADefaultTitle_AndKeepsItsFormattingWhenReopened()
    {
        var user = await TestUser.SignUpAsync(factory, "Writer");
        const string content = "<h1>Notes</h1><ul><li><p><strong>b</strong> <u>u</u></p></li></ul>";

        var created = await (await user.Client.PostAsJsonAsync("/api/documents", new { })).DataAsync();
        var id = created.GetProperty("id").GetGuid();
        await (await user.SaveAsync(id, "Notes", content + "<script>alert(1)</script>")).DataAsync();
        await (await user.RenameAsync(id, "  Renamed  ")).DataAsync();
        var reopened = await (await user.OpenAsync(id)).DataAsync();

        Assert.Equal("Untitled document", created.GetProperty("title").GetString());
        Assert.Equal("Renamed", reopened.GetProperty("title").GetString());
        Assert.Equal(content, reopened.GetProperty("content").GetString());
        Assert.True(reopened.GetProperty("updatedAt").GetDateTime() > reopened.GetProperty("createdAt").GetDateTime());
    }

    [Fact]
    public async Task Saving_WithoutContent_IsRefused_SoItCannotEmptyTheDocument()
    {
        var user = await TestUser.SignUpAsync(factory, "Writer");
        var id = await user.CreateDocumentAsync();

        var error = await (await user.Client.PutAsJsonAsync($"/api/documents/{id}", new { title = "x" })).ErrorAsync(HttpStatusCode.BadRequest);

        Assert.Equal("Content", error.GetProperty("key").GetString());
    }

    [Fact]
    public async Task InvalidRequests_AreRefused()
    {
        var user = await TestUser.SignUpAsync(factory, "Writer");
        var id = await user.CreateDocumentAsync();

        await (await user.RenameAsync(id, " ")).ErrorAsync(HttpStatusCode.BadRequest);
        await (await user.RenameAsync(id, new string('x', 201))).ErrorAsync(HttpStatusCode.BadRequest);
        await (await user.RenameAsync(id, "a\0b")).ErrorAsync(HttpStatusCode.BadRequest);
        await (await user.Client.PostAsync("/api/documents", new StringContent("{ nope", Encoding.UTF8, "application/json"))).ErrorAsync(HttpStatusCode.BadRequest);
        await (await user.Client.GetAsync("/api/nothing-here")).ErrorAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AMarkdownFile_BecomesAnEditableDocument_NamedAfterTheFile()
    {
        var user = await TestUser.SignUpAsync(factory, "Writer");

        var document = await (await user.UploadAsync("Road map.MD", "# Goals\n\n**Ship** it")).DataAsync();

        Assert.Equal("Road map", document.GetProperty("title").GetString());
        Assert.Contains("<h1>Goals</h1>", document.GetProperty("content").GetString());
        Assert.Equal("Owner", document.GetProperty("access").GetString());
        Assert.Contains(document.GetProperty("id").GetGuid(), await user.ListAsync("list"));
    }

    [Fact]
    public async Task ATextFile_KeepsItsLines()
    {
        var user = await TestUser.SignUpAsync(factory, "Writer");

        var document = await (await user.UploadAsync("notes.txt", "one\ntwo\n\nthree")).DataAsync();

        Assert.Equal("<p>one<br>two</p><p>three</p>", document.GetProperty("content").GetString());
    }

    [Fact]
    public async Task FilesThatCannotBecomeADocument_AreRefused()
    {
        var user = await TestUser.SignUpAsync(factory, "Writer");

        foreach (var (name, bytes) in new (string, byte[])[]
        {
            ("report.docx", [1, 2, 3]),
            ("empty.txt", []),
            ("image.txt", [0xFF, 0xD8, 0xFF, 0xE0, 0x00]),
            ("large.txt", new byte[1024 * 1024 + 1])
        })
            Assert.Equal("File", (await (await user.UploadAsync(name, bytes)).ErrorAsync(HttpStatusCode.BadRequest)).GetProperty("key").GetString());

        await (await user.Client.PostAsync("/api/documents/upload", new MultipartFormDataContent { { new StringContent("x"), "other" } }))
            .ErrorAsync(HttpStatusCode.BadRequest);
        Assert.Empty(await user.ListAsync("list"));
    }

    [Fact]
    public async Task TheList_CanBeSearchedSortedAndPaged()
    {
        var user = await TestUser.SignUpAsync(factory, "Writer");
        var budget = await user.CreateDocumentAsync("Budget 100%");
        await user.CreateDocumentAsync("Agenda");
        await user.CreateDocumentAsync("Charter");

        var found = await (await user.Client.PostAsJsonAsync("/api/documents/list", new { searchTerm = "0%" })).DataAsync();
        var page = await (await user.Client.PostAsJsonAsync("/api/documents/list", new { sortBy = "title", sortMode = "asc", pageSize = 1, pageNumber = 2 })).DataAsync();

        Assert.Equal(budget, Assert.Single(found.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
        Assert.Equal(3, page.GetProperty("totalItems").GetInt32());
        Assert.Equal(budget, Assert.Single(page.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
    }
}
