using MediatR;

namespace ProjectService.Application.UseCases.Commands;

public record AdminDeleteProjectCommand(Guid ProjectId) : IRequest;
