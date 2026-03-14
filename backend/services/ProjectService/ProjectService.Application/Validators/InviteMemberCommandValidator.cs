using FluentValidation;
using ProjectService.Application.UseCases.Commands;

namespace ProjectService.Application.Validators;

public class InviteMemberCommandValidator : AbstractValidator<InviteMemberCommand>
{
    public InviteMemberCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithMessage("Project ID is required");

        RuleFor(x => x.InviteeId)
            .NotEmpty().WithMessage("Invitee ID is required");

        RuleFor(x => x.InviterId)
            .NotEmpty().WithMessage("Inviter ID is required");
    }
}

