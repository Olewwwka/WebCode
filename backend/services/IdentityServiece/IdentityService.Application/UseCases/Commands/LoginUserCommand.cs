using IdentityService.Application.Contracts.Responses;
using MediatR;

namespace IdentityService.Application.UseCases.Commands
{
    public record LoginUserCommand(string Email, string Password) : IRequest<AuthReponse>
    {
    }
}
