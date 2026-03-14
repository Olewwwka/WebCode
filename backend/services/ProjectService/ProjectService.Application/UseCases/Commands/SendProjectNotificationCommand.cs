using MediatR;

namespace ProjectService.Application.UseCases.Commands;

public record SendProjectNotificationCommand(
    Guid ProjectId,
    Guid SenderId,
    string Title,
    string Message
) : IRequest<Unit>;


