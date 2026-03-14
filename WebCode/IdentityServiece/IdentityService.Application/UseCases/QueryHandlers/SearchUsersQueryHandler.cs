using IdentityService.Application.DTO;
using IdentityService.Application.UseCases.Queries;
using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Enums;
using MediatR;

namespace IdentityService.Application.UseCases.QueryHandlers
{
    public class SearchUsersQueryHandler : IRequestHandler<SearchUsersQuery, List<UsersSideBarBarModel>>
    {
        private readonly IUsersRepository _usersRepository;
        private readonly IUserFriendRepository _userFriendRepository;

        public SearchUsersQueryHandler(
            IUsersRepository usersRepository,
            IUserFriendRepository userFriendRepository)
        {
            _usersRepository = usersRepository;
            _userFriendRepository = userFriendRepository;
        }

        public async Task<List<UsersSideBarBarModel>> Handle(SearchUsersQuery request, CancellationToken cancellationToken)
        {
            var users = await _usersRepository.SearchUsersAsync(
                request.SearchTerm,
                request.UserId,
                limit: 20,
                cancellationToken);

            var result = new List<UsersSideBarBarModel>();

            foreach (var user in users)
            {
                var relation = await _userFriendRepository.GetRelationAsync(
                    request.UserId,
                    user.Id,
                    cancellationToken);

                var friendStatus = FriendStatus.Rejected; 

                if (relation != null)
                {
                    friendStatus = relation.FriendStatus;
                }

                result.Add(new UsersSideBarBarModel
                {
                    Id = user.Id,
                    Name = user.Name,
                    IsOnline = user.IsOnline,
                    PhotoPath = user.PhotoPath,
                    LastOnline = user.LastOnline,
                    FriendStatus = friendStatus
                });
            }

            return result;
        }
    }
}
