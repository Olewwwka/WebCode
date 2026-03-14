using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ProjectService.API.Services;

public interface IFileHistoryService
{
    Task RecordChangeAsync(Guid projectId, Guid fileId, Guid userId, string userName, string patch, string? previousContent, int startLine, int endLine, string? token = null);
}

public class FileHistoryService : IFileHistoryService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FileHistoryService> _logger;

    public FileHistoryService(HttpClient httpClient, ILogger<FileHistoryService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task RecordChangeAsync(Guid projectId, Guid fileId, Guid userId, string userName, string patch, string? previousContent, int startLine, int endLine, string? token = null)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"api/v1/projects/{projectId}/files/{fileId}/history");
            
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var body = new
            {
                patch,
                previousContent,
                startLine,
                endLine,
                changeType = "Modify"
            };

            request.Content = new StringContent(
                JsonSerializer.Serialize(body),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.SendAsync(request);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to record file change history: {StatusCode}", response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording file change history for file {FileId}", fileId);
        }
    }
}
