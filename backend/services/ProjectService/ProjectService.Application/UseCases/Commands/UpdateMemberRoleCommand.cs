using MediatR;
using ProjectService.Application.DTO;

namespace ProjectService.Application.UseCases.Commands;

public record UpdateMemberRoleCommand(
    Guid ProjectId,
    Guid UserId,
    string NewRole,
    Guid UpdatedBy
) : IRequest<ProjectMemberDto>;

