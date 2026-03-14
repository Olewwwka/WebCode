using IdentityService.Application.DTO;
using MediatR;

namespace IdentityService.Application.UseCases.Queries
{
    public record SearchUsersQuery(string SearchTerm, Guid UserId) : IRequest<List<UsersSideBarBarModel>>
    {
    }
}
