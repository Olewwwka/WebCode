using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using ProjectService.Core.Abstractions.Services;

namespace ProjectService.API.Services;

public class ProjectFileBootstrapService : IProjectFileBootstrapService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ProjectFileBootstrapService> _logger;

    public ProjectFileBootstrapService(
        HttpClient httpClient,
        ILogger<ProjectFileBootstrapService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task CreateInitialFilesAsync(Guid projectId, Guid ownerId, string language, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"api/v1/projects/{projectId}/files/bootstrap",
            new
            {
                ownerId,
                language
            },
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning(
                "File bootstrap request failed for project {ProjectId}. Status={StatusCode}, Body={Body}",
                projectId,
                (int)response.StatusCode,
                body);
        }
    }
}
