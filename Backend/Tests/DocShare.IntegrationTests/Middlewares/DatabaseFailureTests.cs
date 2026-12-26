using System.Text.Json;
using DocShare.WebApi.Helpers;
using DocShare.WebApi.Middlewares;
using Microsoft.AspNetCore.Http;
using Npgsql;

namespace DocShare.IntegrationTests.Middlewares;

public class DatabaseFailureTests
{
    public static TheoryData<Exception> TemporaryFailures =>
    [
        new NpgsqlException("Reading failed.", new TimeoutException()),
        new PostgresException("Shutting down.", "FATAL", "FATAL", PostgresErrorCodes.AdminShutdown)
    ];

    [Theory]
    [MemberData(nameof(TemporaryFailures))]
    public async Task ADatabaseThatDoesNotAnswer_GetsATryAgainMessage(Exception failure)
    {
        var (status, message) = await AnswerToAsync(new InvalidOperationException("Likely transient.", failure));

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, status);
        Assert.Equal(DatabaseFailure.BusyMessage, message);
    }

    [Fact]
    public async Task AnyOtherFailure_StaysAnUnexpectedError()
        => Assert.Equal(StatusCodes.Status500InternalServerError, (await AnswerToAsync(new InvalidOperationException("A bug."))).Status);

    private static async Task<(int Status, string? Message)> AnswerToAsync(Exception failure)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await new GlobalExceptionHandlerMiddleware(_ => throw failure).InvokeAsync(context);

        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        return (context.Response.StatusCode, body.RootElement.GetProperty("errors")[0].GetProperty("message").GetString());
    }
}
