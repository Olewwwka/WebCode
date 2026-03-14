using FluentValidation;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Constants;

namespace ProjectService.Application.Validators;

public class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Project name is required")
            .MaximumLength(ValidationConstants.ProjectNameMaxLength).WithMessage($"Project name must not exceed {ValidationConstants.ProjectNameMaxLength} characters");

        RuleFor(x => x.Description)
            .MaximumLength(ValidationConstants.ProjectDescriptionMaxLength).WithMessage($"Description must not exceed {ValidationConstants.ProjectDescriptionMaxLength} characters")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.Language)
            .IsInEnum().WithMessage("Invalid project language");

        RuleFor(x => x.OwnerId)
            .NotEmpty().WithMessage("Owner ID is required");
    }
}

