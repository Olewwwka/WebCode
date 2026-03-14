using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace NotificationService.Application.Services;

public class UserService : IUserService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<UserService> _logger;

    public UserService(HttpClient httpClient, IConfiguration configuration, ILogger<UserService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        
        var baseUrl = configuration["Services:IdentityService:BaseUrl"] ?? "http://localhost:5001";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    public async Task<string?> GetTelegramIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/api/users/{userId}/telegram-id", cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to get TelegramId for user {UserId}: {StatusCode}", userId, response.StatusCode);
                return null;
            }

            var result = await response.Content.ReadFromJsonAsync<TelegramIdResponse>(cancellationToken: cancellationToken);
            return result?.TelegramId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting TelegramId for user {UserId}", userId);
            return null;
        }
    }

    private class TelegramIdResponse
    {
        public string? TelegramId { get; set; }
    }
}
