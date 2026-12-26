using DocShare.Application.Common;
using DocShare.Application.DTO;
using FluentValidation;

namespace DocShare.Application.Validation;

public sealed class AuthRequestValidator : AbstractValidator<AuthRequest>
{
    public AuthRequestValidator()
    {
        RuleFor(request => request.Email).MustBeAnEmail();
        RuleFor(request => request.Password).NotEmpty().WithMessage("Enter your password.");
    }
}

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public const int NameMaxLength = 100;

    public RegisterRequestValidator()
    {
        RuleFor(request => request.FullName)
            .Cascade(CascadeMode.Stop)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Enter your name.")
            .Must(name => name.Trim().Length <= NameMaxLength).WithMessage($"Use at most {NameMaxLength} characters.")
            .Must(TextRules.HasNoControlCharacters).WithMessage("The name has characters that can't be used.");
        RuleFor(request => request.Email).MustBeAnEmail();
        RuleFor(request => request.Password).Custom((password, context) =>
        {
            if (PasswordPolicy.Problem(password, context.InstanceToValidate.Email.Trim()) is { } problem)
                context.AddFailure(problem);
        });
    }
}
