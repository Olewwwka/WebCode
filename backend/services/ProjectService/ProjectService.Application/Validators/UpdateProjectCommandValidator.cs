using FluentValidation;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Constants;

namespace ProjectService.Application.Validators;

public class UpdateProjectCommandValidator : AbstractValidator<UpdateProjectCommand>
{
    public UpdateProjectCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithMessage("Project ID is required");

        RuleFor(x => x.UpdatedBy)
            .NotEmpty().WithMessage("Updated by user ID is required");

        RuleFor(x => x.Name)
            .MaximumLength(ValidationConstants.ProjectNameMaxLength).WithMessage($"Project name must not exceed {ValidationConstants.ProjectNameMaxLength} characters")
            .When(x => !string.IsNullOrEmpty(x.Name));

        RuleFor(x => x.Description)
            .MaximumLength(ValidationConstants.ProjectDescriptionMaxLength).WithMessage($"Description must not exceed {ValidationConstants.ProjectDescriptionMaxLength} characters")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.Language)
            .IsInEnum().WithMessage("Invalid project language")
            .When(x => x.Language.HasValue);
    }
}

