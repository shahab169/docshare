namespace DocShare.WebApi.Hubs;

/// <summary>The hub's address and the events it sends.</summary>
public static class SignalRConstants
{
    public const string HubPath = "/documentHub";

    public const string ViewersChanged = "ViewersChanged";
    public const string EditorChanged = "EditorChanged";
    public const string ContentChanged = "ContentChanged";
    public const string DocumentSaved = "DocumentSaved";
    public const string AccessChanged = "AccessChanged";
    public const string AccessRemoved = "AccessRemoved";

    public static string GetDocumentGroupName(Guid documentId) => $"document:{documentId}";
}
