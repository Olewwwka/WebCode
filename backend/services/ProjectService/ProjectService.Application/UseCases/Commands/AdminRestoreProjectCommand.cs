using MediatR;

namespace ProjectService.Application.UseCases.Commands;

public record AdminRestoreProjectCommand(Guid ProjectId, Guid AdminId) : IRequest<Unit>;
