using MediatR;

namespace IdentityService.Application.UseCases.Commands
{
    public record DeleteAvatarCommand(Guid UserId) : IRequest
    {
    }
}
