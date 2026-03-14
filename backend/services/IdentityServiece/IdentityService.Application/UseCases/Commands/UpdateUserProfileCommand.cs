using MediatR;

namespace IdentityService.Application.UseCases.Commands;

public record UpdateUserProfileCommand(
    Guid UserId,
    string Name,
    string Email,
    string? TelegramId
) : IRequest;
