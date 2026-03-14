using IdentityService.Application.Contracts.Responses;
using MediatR;

namespace IdentityService.Application.UseCases.Commands
{
    public record RegisterUserCommand(string Name, string Email, string Password) : IRequest<AuthReponse>
    {
    }
}
