using IdentityService.Application.Contracts;
using IdentityService.Application.DTO;
using IdentityService.Application.UseCases.Commands.FriendList;
using IdentityService.Application.UseCases.Queries.FriendList;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IdentityService.API.Controllers
{
    [ApiController]
    [Route("api/friends")]
    public class FriendsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public FriendsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        private Guid GetCurrentUserId()
        {
            var userIdClaim = HttpContext.User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                throw new UnauthorizedAccessException("User is not authenticated.");
            }
            return userId;
        }

        [HttpGet("friends")]
        public async Task<IActionResult> GetAllFriends(CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var query = new GetAllFriendsQuery(userId);

            var result = await _mediator.Send(query, cancellationToken);

            return Ok(result);

        }

        [HttpGet("friends/incoming")]
        public async Task<IActionResult> GetIncomingFriends(CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var query = new GetIncomingRequestsQuery(userId);
            var result = await _mediator.Send(query, cancellationToken);
            return Ok(result);
        }

        [HttpGet("friends/outgoing")]
        public async Task<IActionResult> GetOutgoingFriends(CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var query = new GetOutgoingRequestsQuery(userId);
            var result = await _mediator.Send(query, cancellationToken);
            return Ok(result);
        }

        [HttpPost("friends/accept")]
        public async Task<IActionResult> AcceptFriendAsync(Guid friendId, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var command = new AcceptFriendRequestCommand(userId, friendId);
            var result = await _mediator.Send(command, cancellationToken);
            return Ok(result);
        }

        [HttpPost("friends/decline")]
        public async Task<IActionResult> DeclineFriendAsync(Guid friendId, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var command = new DeclineFriendRequestCommand(userId, friendId);
            var result = await _mediator.Send(command, cancellationToken);
            return Ok(result);
        }

        [HttpPost("friends/send")]
        public async Task<IActionResult> SendFriendRequestAsync(Guid friendId, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var command = new SendFriendRequestCommand(userId, friendId);
            var result = await _mediator.Send(command, cancellationToken);
            return Ok(result);
        }

        [HttpDelete("friends/remove")]
        public async Task<IActionResult> DeleteFriendAsync(Guid friendId, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var command = new RemoveFriendCommand(userId, friendId);
            var result = await _mediator.Send(command, cancellationToken);
            return Ok(result);
        }
    }
}
