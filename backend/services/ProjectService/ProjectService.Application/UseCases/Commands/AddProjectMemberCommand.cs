using MediatR;
using ProjectService.Application.DTO;

namespace ProjectService.Application.UseCases.Commands;

public record AddProjectMemberCommand(
    Guid ProjectId,
    Guid UserId,
    string Role,
    Guid AddedBy
) : IRequest<ProjectMemberDto>;

