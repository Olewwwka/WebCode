namespace NotificationService.Application.Services;

public interface ITelegramService
{
    Task SendMessageAsync(string telegramId, string title, string body, CancellationToken cancellationToken = default);
    Task StartPollingAsync(CancellationToken cancellationToken = default);
    string GetBotUsername();
}
