namespace NotificationService.Application.Services;

public interface IUserService
{
    Task<string?> GetTelegramIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
