using IdentityService.Application.UseCases.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using IdentityService.Application.UseCases.Commands;
using IdentityService.API.Models;

namespace IdentityService.API.Controllers
{
    [ApiController]
    [Route("api/users")]
    public class UsersController : ControllerBase
    {
        private readonly IMediator _mediator;
        public UsersController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("search")]
        [Authorize]
        public async Task<IActionResult> SearchUsers([FromQuery] string query, CancellationToken cancellationToken)
        {
            var userIdClaim = HttpContext.User.Claims
                .FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized();
            }

            var searchQuery = new SearchUsersQuery(query, userId);
            var result = await _mediator.Send(searchQuery, cancellationToken);

            return Ok(result);
        }
        [HttpGet("{userId}")]
        public async Task<IActionResult> GetUserById([FromRoute] Guid userId, CancellationToken cancellationToken)
        {
            var query = new GetUserByIdQuery(userId);
            var result = await _mediator.Send(query, cancellationToken);

            return Ok(result);
        }

        [HttpGet("{userId}/telegram-id")]
        public async Task<IActionResult> GetTelegramId([FromRoute] Guid userId, CancellationToken cancellationToken)
        {
            var query = new GetUserByIdQuery(userId);
            var result = await _mediator.Send(query, cancellationToken);

            if (result == null)
            {
                return NotFound();
            }

            return Ok(new { TelegramId = result.TelegramId });
        }

        [HttpPut("me")]
        [Authorize]
        public async Task<IActionResult> UpdateMe([FromBody] UpdateUserProfileRequest request, CancellationToken cancellationToken)
        {
            var userIdClaim = HttpContext.User.Claims
                .FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized();
            }

            var command = new UpdateUserProfileCommand(
                UserId: userId,
                Name: request.Name,
                Email: request.Email,
                TelegramId: request.TelegramId
            );

            await _mediator.Send(command, cancellationToken);
            return NoContent();
        }
    }
}
