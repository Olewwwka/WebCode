using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Telegram.Bot;

namespace NotificationService.Application.Services;

public class TelegramService : ITelegramService
{
    private readonly TelegramBotClient? _botClient;
    private readonly ILogger<TelegramService> _logger;
    private readonly bool _isEnabled;

    public TelegramService(IConfiguration configuration, ILogger<TelegramService> logger)
    {
        _logger = logger;
        
        var botToken = configuration["Telegram:BotToken"];
        if (!string.IsNullOrEmpty(botToken))
        {
            _botClient = new TelegramBotClient(botToken);
            _isEnabled = true;
            _logger.LogInformation("Telegram bot initialized successfully");
        }
        else
        {
            _isEnabled = false;
            _logger.LogWarning("Telegram bot token not configured. Telegram notifications disabled.");
        }
    }

    public async Task SendMessageAsync(string telegramId, string title, string body, CancellationToken cancellationToken = default)
    {
        if (!_isEnabled || _botClient == null)
        {
            _logger.LogDebug("Telegram notifications disabled, skipping message to {TelegramId}", telegramId);
            return;
        }

        if (string.IsNullOrEmpty(telegramId))
        {
            _logger.LogDebug("TelegramId is empty, skipping notification");
            return;
        }

        try
        {
            if (!long.TryParse(telegramId, out var chatId))
            {
                _logger.LogWarning("Invalid TelegramId format: {TelegramId}", telegramId);
                return;
            }

            var message = $"*{EscapeMarkdown(title)}*\n\n{EscapeMarkdown(body)}";
            
            await _botClient.SendMessage(
                chatId: chatId,
                text: message,
                parseMode: Telegram.Bot.Types.Enums.ParseMode.MarkdownV2,
                cancellationToken: cancellationToken);

            _logger.LogInformation("Telegram message sent to {TelegramId}", telegramId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send Telegram message to {TelegramId}", telegramId);
        }
    }

    public Task StartPollingAsync(CancellationToken cancellationToken = default)
    {
        
        return Task.CompletedTask;
    }

    public string GetBotUsername()
    {
        return _botClient != null ? "bot" : string.Empty;
    }

    private static string EscapeMarkdown(string text)
    {
        
        var specialChars = new[] { '_', '*', '[', ']', '(', ')', '~', '`', '>', '#', '+', '-', '=', '|', '{', '}', '.', '!' };
        foreach (var c in specialChars)
        {
            text = text.Replace(c.ToString(), "\\" + c);
        }
        return text;
    }
}
