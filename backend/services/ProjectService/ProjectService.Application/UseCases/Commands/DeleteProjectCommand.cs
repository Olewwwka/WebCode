using MediatR;

namespace ProjectService.Application.UseCases.Commands;

public record DeleteProjectCommand(
    Guid ProjectId,
    Guid DeletedBy
) : IRequest<Unit>;

