using MediatR;

namespace ProjectService.Application.UseCases.Commands;

public record AdminSetProjectVisibilityCommand(Guid ProjectId, bool IsPublic) : IRequest;

