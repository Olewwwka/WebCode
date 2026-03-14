using IdentityService.Application.UseCases.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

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
        [Authorize]
        public async Task<IActionResult> GetYserById([FromRoute] Guid userId, CancellationToken cancellationToken)
        {
            var query = new GetUserByIdQuery(userId);
            var result = await _mediator.Send(query, cancellationToken);

            return Ok(result);
        }
    }
}
