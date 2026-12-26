using DocShare.WebApi.Hubs;

namespace DocShare.WebApi.Extensions;

/// <summary>Serves the built front end from wwwroot. Only the deployed image has one; in development Vite serves it.</summary>
public static class FrontendHosting
{
    private const string IndexFile = "index.html";

    // Vite puts a hash in these file names, so they never change. Everything else is checked for a newer version.
    private static readonly StaticFileOptions Files = new()
    {
        OnPrepareResponse = file => file.Context.Response.Headers.CacheControl =
            file.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache"
    };

    public static void UseFrontendFiles(this WebApplication app)
    {
        if (app.HasFrontend())
            app.UseStaticFiles(Files);
    }

    /// <summary>Answers the front end's own addresses, such as /documents/shared, with its start page.</summary>
    public static void MapFrontendPages(this WebApplication app)
    {
        if (!app.HasFrontend())
            return;

        // The pattern never matches an empty path, so the start page has its own line.
        app.MapFallbackToFile("/", IndexFile, Files).AllowAnonymous();
        app.MapFallbackToFile($"{{*path:nonfile:regex(^(?!api/|{SignalRConstants.HubPath.TrimStart('/')}).*$)}}", IndexFile, Files)
            .AllowAnonymous();
    }

    private static bool HasFrontend(this WebApplication app) =>
        app.Environment.WebRootFileProvider.GetFileInfo(IndexFile).Exists;
}
