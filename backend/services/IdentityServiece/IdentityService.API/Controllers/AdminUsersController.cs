using IdentityService.Core.Abstractions.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.API.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Policy = "AdminPolicy")]
public class AdminUsersController : ControllerBase
{
    private readonly IUsersRepository _usersRepository;
    private readonly IRolesRepository _rolesRepository;
    private readonly ILogger<AdminUsersController> _logger;

    public AdminUsersController(
        IUsersRepository usersRepository,
        IRolesRepository rolesRepository,
        ILogger<AdminUsersController> logger)
    {
        _usersRepository = usersRepository;
        _rolesRepository = rolesRepository;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllUsers(
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        CancellationToken cancellationToken = default)
    {
        var (users, totalCount) = await _usersRepository.GetAllUsersAsync(page, size, cancellationToken);

        var result = users.Select(u => new
        {
            u.Id,
            u.Name,
            u.Email,
            u.PhotoPath,
            u.IsOnline,
            u.LastOnline,
            u.IsBanned,
            u.BanReason,
            Role = u.Role?.Name
        });

        return Ok(new
        {
            Items = result,
            Page = page,
            PageSize = size,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)size)
        });
    }

    [HttpPut("{userId}/ban")]
    public async Task<IActionResult> SetBanStatus(
        Guid userId,
        [FromBody] BanUserRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _usersRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return NotFound(new { Message = $"User {userId} not found" });
        }

        await _usersRepository.SetBanStatusAsync(userId, request.IsBanned, request.Reason, cancellationToken);

        _logger.LogWarning("Admin {Action} user {UserId}. Reason: {Reason}",
            request.IsBanned ? "banned" : "unbanned", userId, request.Reason);

        return Ok(new { Message = request.IsBanned ? "User banned" : "User unbanned" });
    }

    [HttpPut("{userId}/role")]
    public async Task<IActionResult> SetUserRole(
        Guid userId,
        [FromBody] SetRoleRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _usersRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return NotFound(new { Message = $"User {userId} not found" });
        }

        var role = await _rolesRepository.GetByNameAsync(request.RoleName, cancellationToken);
        if (role == null)
        {
            return BadRequest(new { Message = $"Role '{request.RoleName}' not found" });
        }

        await _usersRepository.SetUserRoleAsync(userId, role.Id, cancellationToken);

        _logger.LogWarning("Admin changed role for user {UserId} to {RoleName}", userId, request.RoleName);

        return Ok(new { Message = $"User role changed to {request.RoleName}" });
    }

    [HttpGet("roles")]
    public async Task<IActionResult> GetAllRoles(CancellationToken cancellationToken)
    {
        var roles = await _rolesRepository.GetAllAsync(cancellationToken);
        return Ok(roles.Select(r => new { r.Id, r.Name }));
    }
}

public class BanUserRequest
{
    public bool IsBanned { get; set; }
    public string? Reason { get; set; }
}

public class SetRoleRequest
{
    public string RoleName { get; set; } = string.Empty;
}
