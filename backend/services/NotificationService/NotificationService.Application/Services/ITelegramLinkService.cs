namespace NotificationService.Application.Services;

public interface ITelegramLinkService
{
    Task<string> GenerateLinkTokenAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Guid?> GetUserIdByTokenAsync(string token, CancellationToken cancellationToken = default);
    Task RemoveTokenAsync(string token, CancellationToken cancellationToken = default);
}
