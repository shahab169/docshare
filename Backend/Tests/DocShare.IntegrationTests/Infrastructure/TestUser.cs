using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace DocShare.IntegrationTests.Infrastructure;

/// <summary>A signed-in user and the calls the tests make as them.</summary>
public sealed record TestUser(HttpClient Client, Guid Id, string Email)
{
    public static async Task<TestUser> SignUpAsync(DocShareApiFactory factory, string name)
    {
        var client = factory.CreateClient();
        var email = $"{name.ToLowerInvariant()}-{Guid.NewGuid():N}@tests.local";
        using var response = await client.PostAsJsonAsync("/api/auth/register", new { fullName = name, email, password = "Teal-Harbour-42" });
        var data = await response.DataAsync();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", data.GetProperty("token").GetString());
        return new TestUser(client, data.GetProperty("user").GetProperty("id").GetGuid(), email);
    }

    public async Task<Guid> CreateDocumentAsync(string title = "Plan", string content = "<p>Hello</p>")
    {
        using var response = await Client.PostAsJsonAsync("/api/documents", new { title, content });
        return (await response.DataAsync()).GetProperty("id").GetGuid();
    }

    public Task<HttpResponseMessage> OpenAsync(Guid id) => Client.GetAsync($"/api/documents/{id}");

    public Task<HttpResponseMessage> SaveAsync(Guid id, string title, string content)
        => Client.PutAsJsonAsync($"/api/documents/{id}", new { title, content });

    public Task<HttpResponseMessage> RenameAsync(Guid id, string title)
        => Client.PutAsJsonAsync($"/api/documents/{id}/title", new { title });

    public Task<HttpResponseMessage> ShareAsync(Guid id, string email, string permission = "Edit")
        => Client.PostAsJsonAsync($"/api/documents/{id}/shares", new { email, permission });

    public Task<HttpResponseMessage> ChangePermissionAsync(Guid id, Guid userId, object? permission)
        => Client.PutAsJsonAsync($"/api/documents/{id}/shares/{userId}", new { permission });

    public Task<HttpResponseMessage> LookupUsersAsync(Guid id, string? searchTerm = null, int pageNumber = 1, int pageSize = 10)
        => Client.PostAsJsonAsync($"/api/documents/{id}/shares/lookup", new { searchTerm, pageNumber, pageSize });

    public Task<HttpResponseMessage> UnshareAsync(Guid id, Guid userId) => Client.DeleteAsync($"/api/documents/{id}/shares/{userId}");

    public Task<HttpResponseMessage> UploadAsync(string fileName, byte[] bytes)
        => Client.PostAsync("/api/documents/upload", new MultipartFormDataContent { { new ByteArrayContent(bytes), "file", fileName } });

    public Task<HttpResponseMessage> UploadAsync(string fileName, string text) => UploadAsync(fileName, Encoding.UTF8.GetBytes(text));

    public async Task<List<Guid>> ListAsync(string list)
    {
        using var response = await Client.PostAsJsonAsync($"/api/documents/{list}", new { pageSize = 100 });
        return (await response.DataAsync()).GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToList();
    }
}

public static class ResponseExtensions
{
    /// <summary>The data of a successful answer.</summary>
    public static async Task<JsonElement> DataAsync(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{(int)response.StatusCode}: {body}");
        var root = JsonDocument.Parse(body).RootElement;
        Assert.True(root.GetProperty("success").GetBoolean());
        return root.GetProperty("data");
    }

    /// <summary>Checks the status and the response shape, and returns the first error.</summary>
    public static async Task<JsonElement> ErrorAsync(this HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{(int)response.StatusCode}: {body}");
        var root = JsonDocument.Parse(body).RootElement;
        Assert.False(root.GetProperty("success").GetBoolean());
        return root.GetProperty("errors")[0];
    }
}
