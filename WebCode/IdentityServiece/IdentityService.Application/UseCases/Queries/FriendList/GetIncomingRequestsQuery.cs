using IdentityService.Application.DTO;
using MediatR;

namespace IdentityService.Application.UseCases.Queries.FriendList
{
    public record GetIncomingRequestsQuery(Guid UserId) : IRequest<List<UsersSideBarBarModel>>
    {
    }
}
