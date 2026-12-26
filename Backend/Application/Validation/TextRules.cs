using DocShare.Core.Domain.Entities;
using FluentValidation;

namespace DocShare.Application.Validation;

/// <summary>Checks that several requests share.</summary>
internal static class TextRules
{
    public const int EmailMaxLength = 256;
    public const int ContentMaxLength = 1_000_000;

    public static IRuleBuilderOptions<T, string> MustBeAnEmail<T>(this IRuleBuilderInitial<T, string> rule)
        => rule.Cascade(CascadeMode.Stop)
            .Must(EmailFormat.IsValid).WithMessage("Enter a valid email address.")
            .Must(email => email.Trim().Length <= EmailMaxLength).WithMessage($"Use at most {EmailMaxLength} characters.");

    public static IRuleBuilderOptions<T, string?> MustFitATitle<T>(this IRuleBuilder<T, string?> rule)
        => rule.Must(title => (title?.Trim().Length ?? 0) <= Document.TitleMaxLength).WithMessage($"Use at most {Document.TitleMaxLength} characters.")
            .Must(HasNoControlCharacters).WithMessage("The title has characters that can't be used.");

    public static IRuleBuilderOptions<T, string?> MustFitADocument<T>(this IRuleBuilder<T, string?> rule)
        => rule.Must(content => (content?.Length ?? 0) <= ContentMaxLength).WithMessage("The document is too long to save.");

    // PostgreSQL refuses some of them, and none belongs in a name.
    public static bool HasNoControlCharacters(string? text) => text == null || !text.Any(char.IsControl);
}
