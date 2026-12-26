using System.Net;
using DocShare.Application.Abstractions;
using Ganss.Xss;
using Markdig;

namespace DocShare.Infrastructure.Documents;

/// <summary>Allows only the formatting the editor offers, so what is stored can always be reopened and is safe for everyone it is shared with.</summary>
public sealed class DocumentHtmlConverter : IDocumentHtmlConverter
{
    private static readonly string[] AllowedTags =
    [
        "p", "br", "h1", "h2", "h3", "h4", "h5", "h6", "strong", "b", "em", "i", "u", "s",
        "ul", "ol", "li", "blockquote", "code", "pre", "hr", "a"
    ];

    // Their text is code, not something the writer typed.
    private static readonly HashSet<string> TagsRemovedWithTheirText = new(StringComparer.OrdinalIgnoreCase)
    {
        "script", "style", "template", "noscript", "iframe", "object", "embed", "svg", "math"
    };

    // Raw HTML inside a Markdown file is shown as the text it is.
    private static readonly MarkdownPipeline Markdown = new MarkdownPipelineBuilder().DisableHtml().Build();

    private readonly HtmlSanitizer _sanitizer = CreateSanitizer();

    // HTML turns a NUL into a symbol, and PostgreSQL text can't store one.
    public string Sanitize(string html) => _sanitizer.Sanitize(html.Replace("\0", string.Empty));

    public string FromPlainText(string text)
    {
        var paragraphs = text.ReplaceLineEndings("\n")
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(paragraph => paragraph.Trim('\n'))
            .Where(paragraph => !string.IsNullOrWhiteSpace(paragraph))
            .Select(paragraph => $"<p>{WebUtility.HtmlEncode(paragraph).Replace("\n", "<br>")}</p>");
        return Sanitize(string.Concat(paragraphs));
    }

    public string FromMarkdown(string markdown) => Sanitize(Markdig.Markdown.ToHtml(markdown, Markdown));

    private static HtmlSanitizer CreateSanitizer()
    {
        var sanitizer = new HtmlSanitizer { KeepChildNodes = true };
        Keep(sanitizer.AllowedTags, AllowedTags);
        Keep(sanitizer.AllowedAttributes, "href", "start");
        Keep(sanitizer.AllowedSchemes, "http", "https", "mailto");
        sanitizer.AllowedCssProperties.Clear();
        sanitizer.RemovingTag += (_, removing) =>
        {
            if (TagsRemovedWithTheirText.Contains(removing.Tag.LocalName))
                removing.Tag.TextContent = string.Empty;
        };
        return sanitizer;
    }

    private static void Keep(ISet<string> set, params string[] values)
    {
        set.Clear();
        set.UnionWith(values);
    }
}
