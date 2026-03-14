using MediatR;
using ProjectService.Application.DTO;
using ProjectService.Core.Enums;

namespace ProjectService.Application.UseCases.Commands;

public record UpdateProjectCommand(
    Guid ProjectId,
    Guid UpdatedBy,
    string? Name,
    string? Description,
    ProjectLanguage? Language,
    bool? IsPublic
) : IRequest<ProjectDto>;

