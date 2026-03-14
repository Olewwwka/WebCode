using IdentityService.Application.UseCases.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IdentityService.API.Controllers
{
    [ApiController]
    [Route("api/upload")]
    [Authorize]
    public class UploadController : ControllerBase
    {
        private readonly IMediator _mediator;

        public UploadController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("avatar")]
        public async Task<IActionResult> UploadAvatar(IFormFile file, CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("File is required");
            }

            var userId = GetCurrentUserId();

            using var fileStream = file.OpenReadStream();
            var command = new UploadAvatarCommand(
                FileStream: fileStream,
                FileName: file.FileName,
                FileSize: file.Length,
                UserId: userId
            );

            var result = await _mediator.Send(command, cancellationToken);

            return Ok(result);
        }

        [HttpDelete("avatar")]
        public async Task<IActionResult> DeleteAvatar(CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var command = new DeleteAvatarCommand(userId);

            await _mediator.Send(command, cancellationToken);

            return Ok();
        }

        private Guid GetCurrentUserId()
        {
            var userIdClaim = HttpContext.User.Claims
                .FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                throw new UnauthorizedAccessException("User is not authenticated.");
            }
            return userId;
        }
    }
}