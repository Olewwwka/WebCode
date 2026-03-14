using IdentityService.Application.DTO;
using MediatR;

namespace IdentityService.Application.UseCases.Queries.FriendList
{
    public record GetAllFriendsQuery(Guid UserId) : IRequest<List<UsersSideBarBarModel>>
    {
    }
}
