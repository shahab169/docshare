using System.Net;
using System.Net.Http.Json;
using DocShare.IntegrationTests.Infrastructure;

namespace DocShare.IntegrationTests.Auth;

[Collection(ApiCollection.Name)]
public class AuthTests(DocShareApiFactory factory)
{
    [Fact]
    public async Task ASeededUser_CanSignIn_AndTheTokenWorks()
    {
        var client = factory.CreateClient();

        var data = await (await client.PostAsJsonAsync("/api/auth/login",
            new { email = " Seeded@Tests.local ", password = DocShareApiFactory.SeededPassword })).DataAsync();
        client.DefaultRequestHeaders.Authorization = new("Bearer", data.GetProperty("token").GetString());
        var me = await (await client.GetAsync("/api/me")).DataAsync();

        Assert.Equal(DocShareApiFactory.SeededEmail, me.GetProperty("email").GetString());
        Assert.Equal("Seeded User", me.GetProperty("fullName").GetString());
    }

    [Fact]
    public async Task AWrongPassword_AndAnUnknownEmail_GetTheSameAnswer()
    {
        var client = factory.CreateClient();

        var wrong = await (await client.PostAsJsonAsync("/api/auth/login",
            new { email = DocShareApiFactory.SeededEmail, password = "nope" })).ErrorAsync(HttpStatusCode.Unauthorized);
        var unknown = await (await client.PostAsJsonAsync("/api/auth/login",
            new { email = "nobody@tests.local", password = "nope" })).ErrorAsync(HttpStatusCode.Unauthorized);

        Assert.Equal(wrong.GetProperty("message").GetString(), unknown.GetProperty("message").GetString());
    }

    [Fact]
    public async Task AnEmail_CanSignUpOnlyOnce_WhateverItsLetterCase()
    {
        var user = await TestUser.SignUpAsync(factory, "First");

        var error = await (await factory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new { fullName = "Second", email = user.Email.ToUpperInvariant(), password = "Teal-Harbour-42" })).ErrorAsync(HttpStatusCode.BadRequest);

        Assert.Equal("Email", error.GetProperty("key").GetString());
    }

    [Theory]
    [InlineData("", "a@tests.local", "Teal-Harbour-42", "FullName")]
    [InlineData("A", "not-an-email", "Teal-Harbour-42", "Email")]
    [InlineData("A", "a@tests.local", "short", "Password")]
    public async Task InvalidSignUps_AreRefused(string fullName, string email, string password, string key)
    {
        var error = await (await factory.CreateClient().PostAsJsonAsync("/api/auth/register", new { fullName, email, password }))
            .ErrorAsync(HttpStatusCode.BadRequest);

        Assert.Equal(key, error.GetProperty("key").GetString());
    }
}
