using IdentityService.Application.UseCases.Commands.FriendList;
using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Abstractions.Services;
using MediatR;

namespace IdentityService.Application.UseCases.CommandHandlers.FriendList
{
    public class RemoveFriendCommandHandler : IRequestHandler<RemoveFriendCommand, bool>
    {
        private readonly IUsersRepository _usersRepository;
        private readonly IUserFriendRepository _userFriendRepository;
        private readonly IFriendsNotifier _friendsNotifier;
        public RemoveFriendCommandHandler(
            IUsersRepository usersRepository,
            IUserFriendRepository userFriendRepository,
            IFriendsNotifier friendsNotifier)
        {
            _usersRepository = usersRepository;
            _userFriendRepository = userFriendRepository;
            _friendsNotifier = friendsNotifier;
        }
        public async Task<bool> Handle(RemoveFriendCommand request, CancellationToken cancellationToken)
        {
            var relation = await _userFriendRepository.GetRelationAsync(request.UserId, request.FriendId, cancellationToken);

            if (relation is null)
                throw new Exception("Friend relationship not found.");

            await _userFriendRepository.RemoveFriend(request.UserId, request.FriendId, cancellationToken);

            
            await _friendsNotifier.FriendRemoved(request.UserId, request.FriendId, cancellationToken);

            return true;
        }
    }
}
