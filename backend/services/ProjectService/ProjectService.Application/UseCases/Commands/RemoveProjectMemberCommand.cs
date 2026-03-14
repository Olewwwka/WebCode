using MediatR;

namespace ProjectService.Application.UseCases.Commands;

public record RemoveProjectMemberCommand(
    Guid ProjectId,
    Guid UserId,
    Guid RemovedBy
) : IRequest<Unit>;

