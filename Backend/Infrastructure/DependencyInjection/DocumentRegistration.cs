using DocShare.Application.Abstractions;
using DocShare.Infrastructure.Documents;
using Microsoft.Extensions.DependencyInjection;

namespace DocShare.Infrastructure;

/// <summary>Turning files and editor input into safe HTML, and who has which document open.</summary>
internal static class DocumentRegistration
{
    public static IServiceCollection AddDocuments(this IServiceCollection services)
        => services
            .AddSingleton<IDocumentHtmlConverter, DocumentHtmlConverter>()
            .AddSingleton<ILiveDocumentStore, LiveDocumentStore>();
}
