using ProjectService.Core.Enums;

namespace ProjectService.Application.Contracts.Requests;

public record UpdateProjectRequest(
    string? Name,
    string? Description,
    ProjectLanguage? Language,
    bool? IsPublic
);

