using MediatR;

namespace ProjectService.Application.UseCases.Commands;

public record AdminChangeProjectOwnerCommand(Guid ProjectId, Guid NewOwnerId) : IRequest;

