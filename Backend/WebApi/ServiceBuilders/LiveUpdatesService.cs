using System.Text.Json.Serialization;
using DocShare.Application.Abstractions;
using DocShare.WebApi.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace DocShare.WebApi.ServiceBuilders;

public static class LiveUpdatesService
{
    // Room for the longest document that can be saved (1,000,000 characters), whatever the alphabet.
    private const int MaximumMessageBytes = 4 * 1024 * 1024;

    public static IServiceCollection AddLiveUpdates(this IServiceCollection services)
    {
        services.AddSignalR(options =>
        {
            options.MaximumReceiveMessageSize = MaximumMessageBytes;
            options.AddFilter<HubExceptionFilter>();
        }).AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddSingleton<IDocumentLivePublisher, DocumentLivePublisher>();
        return services;
    }
}
