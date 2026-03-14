using MediatR;
using ProjectService.Application.DTO;

namespace ProjectService.Application.UseCases.Commands;

public record InviteMemberCommand(
    Guid ProjectId,
    Guid InviteeId,
    Guid InviterId
) : IRequest<ProjectInviteDto>;

