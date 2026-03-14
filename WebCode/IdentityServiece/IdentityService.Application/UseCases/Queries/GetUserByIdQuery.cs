using IdentityService.Application.DTO;
using MediatR;

namespace IdentityService.Application.UseCases.Queries
{
    public record GetUserByIdQuery(Guid userId) : IRequest<UserDto>
    {
    }
}
