using MediatR;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Entities;
using ProjectService.Core.Enums;
using ProjectService.Core.Exceptions;

namespace ProjectService.Application.UseCases.CommandHandlers;

public class CancelInviteCommandHandler : IRequestHandler<CancelInviteCommand>
{
    private readonly IProjectInviteRepository _inviteRepository;

    public CancelInviteCommandHandler(IProjectInviteRepository inviteRepository)
    {
        _inviteRepository = inviteRepository;
    }

    public async Task Handle(CancelInviteCommand request, CancellationToken cancellationToken)
    {
        var invite = await _inviteRepository.GetByIdAsync(request.InviteId, cancellationToken);
        if (invite == null)
        {
            throw new ProjectNotFoundException($"Invite with id {request.InviteId} not found");
        }

        
        if (invite.InviterId != request.UserId)
        {
            throw new ProjectAccessDeniedException($"User {request.UserId} does not have permission to cancel invite {request.InviteId}");
        }

        if (invite.Status != ProjectInviteStatus.Invited)
        {
            throw new InvalidProjectOperationException($"Cannot cancel invite that is already {invite.Status}");
        }

        await _inviteRepository.DeleteAsync(invite, cancellationToken);
    }
}


