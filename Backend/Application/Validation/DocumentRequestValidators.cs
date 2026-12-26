using DocShare.Application.DTO;
using FluentValidation;

namespace DocShare.Application.Validation;

public sealed class CreateDocumentRequestValidator : AbstractValidator<CreateDocumentRequest>
{
    public CreateDocumentRequestValidator()
    {
        RuleFor(request => request.Title).MustFitATitle();
        RuleFor(request => request.Content).MustFitADocument();
    }
}

public sealed class SaveDocumentRequestValidator : AbstractValidator<SaveDocumentRequest>
{
    public SaveDocumentRequestValidator()
    {
        RuleFor(request => request.Title).MustFitATitle();
        RuleFor(request => request.Content)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("The document's content is missing.")
            .MustFitADocument();
    }
}

public sealed class LiveChangeValidator : AbstractValidator<LiveChange>
{
    public LiveChangeValidator()
    {
        RuleFor(change => change.Title).MustFitATitle();
        RuleFor(change => change.Content).MustFitADocument();
    }
}

public sealed class RenameDocumentRequestValidator : AbstractValidator<RenameDocumentRequest>
{
    public RenameDocumentRequestValidator()
    {
        RuleFor(request => request.Title)
            .Cascade(CascadeMode.Stop)
            .Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage("Enter a title.")
            .MustFitATitle();
    }
}

public sealed class ShareDocumentRequestValidator : AbstractValidator<ShareDocumentRequest>
{
    public ShareDocumentRequestValidator()
    {
        RuleFor(request => request.Email).MustBeAnEmail();
        RuleFor(request => request.Permission).IsInEnum().WithMessage(ChangeSharePermissionRequestValidator.Message);
    }
}

public sealed class ChangeSharePermissionRequestValidator : AbstractValidator<ChangeSharePermissionRequest>
{
    public const string Message = "Choose whether this person can view or edit.";

    public ChangeSharePermissionRequestValidator()
    {
        RuleFor(request => request.Permission)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage(Message)
            .IsInEnum().WithMessage(Message);
    }
}
