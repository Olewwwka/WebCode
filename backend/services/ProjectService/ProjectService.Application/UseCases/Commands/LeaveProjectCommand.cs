using MediatR;

namespace ProjectService.Application.UseCases.Commands;

public record LeaveProjectCommand(
    Guid ProjectId,
    Guid UserId
) : IRequest<Unit>;


