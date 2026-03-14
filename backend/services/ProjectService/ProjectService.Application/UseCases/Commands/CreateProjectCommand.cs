using MediatR;
using ProjectService.Application.DTO;
using ProjectService.Core.Enums;

namespace ProjectService.Application.UseCases.Commands;

public record CreateProjectCommand(
    string Name,
    string? Description,
    ProjectLanguage Language,
    bool IsPublic,
    Guid OwnerId
) : IRequest<ProjectDto>;

