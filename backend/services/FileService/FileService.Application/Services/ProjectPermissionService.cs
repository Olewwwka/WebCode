using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;

namespace FileService.Application.Services;

public class ProjectServiceOptions
{
    public const string SectionName = "ProjectService";

    public string BaseUrl { get; set; } = "http://localhost:5074/api/v1/";
    public int Timeout { get; set; } = 30;
}

public class ProjectPermissionService : IProjectPermissionService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<ProjectPermissionService> _logger;
    private readonly ProjectServiceOptions _options;

    public ProjectPermissionService(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<ProjectServiceOptions> options,
        ILogger<ProjectPermissionService> logger)
    {
        _options = options.Value;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _httpContextAccessor = httpContextAccessor;
    }

    private HttpClient CreateHttpClient()
    {
        var client = _httpClientFactory.CreateClient("ProjectService");
        if (client.BaseAddress == null)
        {
            client.BaseAddress = new Uri(_options.BaseUrl);
        }
        client.Timeout = TimeSpan.FromSeconds(_options.Timeout);

        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext != null)
        {
            var authHeader = httpContext.Request.Headers["Authorization"].FirstOrDefault();
            if (!string.IsNullOrEmpty(authHeader))
            {
                var token = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                    ? authHeader.Substring(7)
                    : authHeader;

                if (client.DefaultRequestHeaders.Authorization != null)
                {
                    client.DefaultRequestHeaders.Remove("Authorization");
                }

                client.DefaultRequestHeaders.Authorization = 
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                _logger.LogInformation("Added authorization header to HttpClient, BaseAddress: {BaseAddress}, Token length: {TokenLength}", 
                    client.BaseAddress, token.Length);
            }
            else
            {
                _logger.LogWarning("Authorization header is missing in request");
            }
        }
        else
        {
            _logger.LogWarning("HttpContext is null");
        }

        return client;
    }

    private async Task<ProjectPermissionsResponse?> GetPermissionsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        try
        {
            using var httpClient = CreateHttpClient();
            var url = $"projects/{projectId}/permissions/me";
            _logger.LogInformation("Requesting permissions for project {ProjectId} from {Base}{Url}", projectId, httpClient.BaseAddress, url);
            var response = await httpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("Failed to get permissions: {Status} {Content}", response.StatusCode, content);
                return null;
            }

            var dto = await response.Content.ReadFromJsonAsync<ProjectPermissionsResponse>(cancellationToken: cancellationToken);
            return dto;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting permissions for project {ProjectId}", projectId);
            return null;
        }
    }

    public async Task<bool> CanViewFilesAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        var perms = await GetPermissionsAsync(projectId, cancellationToken);
        if (perms == null) return false;
        return perms.IsOwner ||
               perms.Permissions.HasFlag(PermissionFlags.FullAccess) ||
               perms.Permissions.HasFlag(PermissionFlags.ViewFiles);
    }

    public async Task<bool> CanEditFilesAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        var perms = await GetPermissionsAsync(projectId, cancellationToken);
        if (perms == null) return false;

        if (perms.IsOwner) return true;
        var p = perms.Permissions;
        return p.HasFlag(PermissionFlags.FullAccess) ||
               p.HasFlag(PermissionFlags.EditFiles) ||
               p.HasFlag(PermissionFlags.CreateFiles) ||
               p.HasFlag(PermissionFlags.DeleteFiles);
    }

    public async Task<bool> CanManageProjectAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        var perms = await GetPermissionsAsync(projectId, cancellationToken);
        if (perms == null) return false;
        if (perms.IsOwner) return true;
        var p = perms.Permissions;
        return p.HasFlag(PermissionFlags.FullAccess) ||
               p.HasFlag(PermissionFlags.ManageProject) ||
               p.HasFlag(PermissionFlags.ManageMembers);
    }

    private class ProjectPermissionsResponse
    {
        public Guid ProjectId { get; set; }
        public bool IsOwner { get; set; }
        public PermissionFlags Permissions { get; set; }
    }

    [Flags]
    private enum PermissionFlags
    {
        None = 0,
        FullAccess = 1 << 0,
        ViewFiles = 1 << 1,
        EditFiles = 1 << 2,
        CreateFiles = 1 << 3,
        DeleteFiles = 1 << 4,
        Chat = 1 << 5,
        ManageMembers = 1 << 6,
        ManageProject = 1 << 7
    }
}
