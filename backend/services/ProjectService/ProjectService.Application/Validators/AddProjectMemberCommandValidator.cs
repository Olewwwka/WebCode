using FluentValidation;
using ProjectService.Application.UseCases.Commands;

namespace ProjectService.Application.Validators;

public class AddProjectMemberCommandValidator : AbstractValidator<AddProjectMemberCommand>
{
    public AddProjectMemberCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithMessage("Project ID is required");

        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");

        RuleFor(x => x.Role)
            .NotEmpty().WithMessage("Role is required")
            .MaximumLength(50).WithMessage("Role must not exceed 50 characters");

        RuleFor(x => x.AddedBy)
            .NotEmpty().WithMessage("Added by user ID is required");
    }
}

