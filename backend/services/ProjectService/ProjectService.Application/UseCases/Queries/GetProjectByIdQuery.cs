using MediatR;
using ProjectService.Application.DTO;

namespace ProjectService.Application.UseCases.Queries;

public record GetProjectByIdQuery(
    Guid ProjectId,
    Guid? UserId,
    bool IsAdmin = false
) : IRequest<ProjectDto?>;

