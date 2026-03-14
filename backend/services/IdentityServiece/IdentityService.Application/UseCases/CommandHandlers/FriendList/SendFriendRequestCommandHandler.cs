using IdentityService.Application.UseCases.Commands.FriendList;
using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Entities;
using IdentityService.Core.Exceptions;
using IdentityService.Core.Abstractions.Services;
using MediatR;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

namespace IdentityService.Application.UseCases.CommandHandlers.FriendList
{
    public class SendFriendRequestCommandHandler : IRequestHandler<SendFriendRequestCommand, bool>
    {
        private readonly IUsersRepository _usersRepository;
        private readonly IUserFriendRepository _userFriendRepository;
        private readonly IFriendsNotifier _friendsNotifier;
        private readonly IEventPublisher _eventPublisher;
        public SendFriendRequestCommandHandler(
            IUsersRepository usersRepository,
            IUserFriendRepository userFriendRepository,
            IFriendsNotifier friendsNotifier,
            IEventPublisher eventPublisher)
        {
            _usersRepository = usersRepository;
            _userFriendRepository = userFriendRepository;
            _friendsNotifier = friendsNotifier;
            _eventPublisher = eventPublisher;
        }
        public async Task<bool> Handle(SendFriendRequestCommand request, CancellationToken cancellationToken)
        {
            if (request.UserId == request.FriendId)
                return false;

            var existingUser = await _usersRepository.GetByIdAsync(request.UserId, cancellationToken);

            if(existingUser is null)
            {
                throw new UserNotFoundException($"User with id {request.UserId} not found!");
            }

            var existingFriend= await _usersRepository.GetByIdAsync(request.FriendId, cancellationToken);

            if (existingFriend is null)
            {
                throw new UserNotFoundException($"User with id {request.FriendId} not found!");
            }

            var existingRequest = await _userFriendRepository.GetRelationAsync(request.UserId, request.FriendId, cancellationToken);

            if (existingRequest is not null)
            {
                throw new RequestAlreadyExistsException("You already have request of friend to this user!");
            }

            var incomingRequest = await _userFriendRepository.GetRelationAsync(request.FriendId, request.UserId, cancellationToken);

            if(incomingRequest is not null && incomingRequest.FriendStatus == Core.Enums.FriendStatus.Pending)
            {
                await _userFriendRepository.ChangeFriendStatus(incomingRequest, Core.Enums.FriendStatus.Friend, cancellationToken);

                
                await _friendsNotifier.FriendRequestAccepted(request.UserId, request.FriendId, cancellationToken);

                
                var acceptedEvent = new FriendRequestAcceptedEvent
                {
                    RequestId = incomingRequest.Id,
                    UserAId = request.UserId,
                    UserBId = request.FriendId,
                    UserAName = existingUser.Name,
                    UserBName = existingFriend.Name,
                    AcceptedAt = DateTime.UtcNow
                };
                await _eventPublisher.PublishAsync(acceptedEvent, cancellationToken);

                return true;
            }

            var relation = new UserFriend()
            {
                UserId = request.UserId,
                FriendId = request.FriendId,
                FriendStatus = Core.Enums.FriendStatus.Pending
            };

            await _userFriendRepository.SendFriendRequest(relation, cancellationToken);

            
            await _friendsNotifier.FriendRequestReceived(request.FriendId, request.UserId, cancellationToken);

            
            var sentEvent = new FriendRequestSentEvent
            {
                RequestId = relation.Id,
                FromUserId = request.UserId,
                ToUserId = request.FriendId,
                FromUserName = existingUser.Name,
                SentAt = DateTime.UtcNow
            };
            await _eventPublisher.PublishAsync(sentEvent, cancellationToken);

            return true;
        }
    }
}
