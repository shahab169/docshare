using System.Text;
using DocShare.Application.DTO;
using DocShare.Application.Exceptions;
using DocShare.Core.Domain.Entities;

namespace DocShare.Application.Documents;

/// <summary>Which files can become a document, and how their text is read.</summary>
public static class DocumentFileRules
{
    public const int MaxFileBytes = 1024 * 1024;
    public const string MarkdownExtension = ".md";
    public const string TextExtension = ".txt";

    /// <summary>The file's lower-case extension. Throws when the file can't be used.</summary>
    public static string Check(UploadedFile? file)
    {
        if (file == null)
            throw FileError("Choose a file to upload.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (MarkdownExtension or TextExtension))
            throw FileError("Only .txt and .md files can be uploaded.");
        if (file.Length == 0)
            throw FileError("This file is empty.");
        if (file.Length > MaxFileBytes)
            throw FileError("This file is too large. The limit is 1 MB.");
        return extension;
    }

    public static async Task<string> ReadTextAsync(UploadedFile file, CancellationToken cancellationToken = default)
    {
        // Strict UTF-8, so a renamed image or an unknown encoding is refused instead of becoming a page of symbols.
        var strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        using var reader = new StreamReader(file.Content, strict, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        string text;
        try
        {
            text = await reader.ReadToEndAsync(cancellationToken);
        }
        catch (DecoderFallbackException)
        {
            throw NotTextError();
        }

        return text.Contains('\0') ? throw NotTextError() : text;
    }

    public static string TitleFrom(string fileName)
    {
        var name = new string(Path.GetFileNameWithoutExtension(fileName).Where(character => !char.IsControl(character)).ToArray()).Trim();
        if (name.Length > Document.TitleMaxLength)
            name = name[..Document.TitleMaxLength].Trim();
        return name.Length == 0 ? Document.DefaultTitle : name;
    }

    private static UserVisibleException NotTextError() => FileError("This file isn't readable text. Save it as UTF-8 and try again.");

    private static UserVisibleException FileError(string message) => new(message, key: "File");
}
