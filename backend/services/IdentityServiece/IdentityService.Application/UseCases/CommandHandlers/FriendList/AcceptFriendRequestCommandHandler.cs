using IdentityService.Application.UseCases.Commands.FriendList;
using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Abstractions.Services;
using IdentityService.Core.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

namespace IdentityService.Application.UseCases.CommandHandlers.FriendList
{
    public class AcceptFriendRequestCommandHandler : IRequestHandler<AcceptFriendRequestCommand, bool>
    {
        private readonly IUsersRepository _usersRepository;
        private readonly IUserFriendRepository _userFriendRepository;
        private readonly IFriendsNotifier _friendsNotifier;
        private readonly IEventPublisher _eventPublisher;
        private readonly ILogger<AcceptFriendRequestCommandHandler> _logger;
        public AcceptFriendRequestCommandHandler(
            IUsersRepository usersRepository,
            IUserFriendRepository userFriendRepository,
            IFriendsNotifier friendsNotifier,
            IEventPublisher eventPublisher,
            ILogger<AcceptFriendRequestCommandHandler> logger)
        {
            _usersRepository = usersRepository;
            _userFriendRepository = userFriendRepository;
            _friendsNotifier = friendsNotifier;
            _eventPublisher = eventPublisher;
            _logger = logger;
        }
        public async Task<bool> Handle(AcceptFriendRequestCommand request, CancellationToken cancellationToken)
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
            await PublishSafelyAsync(acceptedEvent, cancellationToken);

            return true;
        }

        private async Task PublishSafelyAsync(IEvent @event, CancellationToken cancellationToken)
        {
            using var publishCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            publishCts.CancelAfter(TimeSpan.FromSeconds(2));

            try
            {
                await _eventPublisher.PublishAsync(@event, publishCts.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("Timed out publishing {EventType}", @event.EventType);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to publish {EventType}", @event.EventType);
            }
        }
    }
}
