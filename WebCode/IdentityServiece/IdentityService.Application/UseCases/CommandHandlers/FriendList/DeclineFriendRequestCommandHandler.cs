using IdentityService.Application.UseCases.Commands.FriendList;
using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Exceptions;
using MediatR;

namespace IdentityService.Application.UseCases.CommandHandlers.FriendList
{
    public class DeclineFriendRequestCommandHandler : IRequestHandler<DeclineFriendRequestCommand, bool>
    {
        private readonly IUsersRepository _usersRepository;
        private readonly IUserFriendRepository _userFriendRepository;
        public DeclineFriendRequestCommandHandler(IUsersRepository usersRepository, IUserFriendRepository userFriendRepository)
        {
            _usersRepository = usersRepository;
            _userFriendRepository = userFriendRepository;
        }
        public async Task<bool> Handle(DeclineFriendRequestCommand request, CancellationToken cancellationToken)
        {
            var existingUser = await _usersRepository.GetByIdAsync(request.UserId, cancellationToken);
            if (existingUser is null)
                throw new UserNotFoundException($"User with id {request.UserId} not found!");

            var existingFriend = await _usersRepository.GetByIdAsync(request.FriendId, cancellationToken);
            if (existingFriend is null)
                throw new UserNotFoundException($"User with id {request.FriendId} not found!");

            var incomingRequest = await _userFriendRepository.GetRelationAsync(request.FriendId, request.UserId, cancellationToken);
            if (incomingRequest is null || incomingRequest.FriendStatus != Core.Enums.FriendStatus.Pending)
                throw new Exception("No pending friend request found from this user!");

            await _userFriendRepository.ChangeFriendStatus(incomingRequest, Core.Enums.FriendStatus.Rejected, cancellationToken);

            return true;
        }
    }
}
