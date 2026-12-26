namespace DocShare.Application.Abstractions;

/// <summary>Produces the HTML a document stores. Everything it returns is safe to show in a browser.</summary>
public interface IDocumentHtmlConverter
{
    /// <summary>Keeps the formatting the editor supports and removes everything else, such as scripts.</summary>
    string Sanitize(string html);

    string FromPlainText(string text);
    string FromMarkdown(string markdown);
}
