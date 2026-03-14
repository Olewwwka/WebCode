using ProjectService.Core.Enums;

namespace ProjectService.Application.Contracts.Requests;

public record CreateProjectRequest(
    string Name,
    string? Description,
    ProjectLanguage Language,
    bool IsPublic = false
);

