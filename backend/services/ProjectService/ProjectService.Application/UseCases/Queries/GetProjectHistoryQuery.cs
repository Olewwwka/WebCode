using MediatR;
using ProjectService.Application.DTO;

namespace ProjectService.Application.UseCases.Queries;

public record GetProjectHistoryQuery(
    Guid ProjectId,
    Guid? UserId = null,
    int Limit = 50
) : IRequest<IEnumerable<ProjectHistoryDto>>;

