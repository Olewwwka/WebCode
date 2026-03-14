using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RunnerService.Core.Abstractions;

namespace RunnerService.Infrastructure.Services;

public class FileServiceClientOptions
{
    public const string SectionName = "FileService";
    public string BaseUrl { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 30;
}

public class FileServiceClient : IFileServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FileServiceClient> _logger;
    private readonly FileServiceClientOptions _options;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public FileServiceClient(
        IHttpClientFactory httpClientFactory,
        IOptions<FileServiceClientOptions> options,
        IHttpContextAccessor httpContextAccessor,
        ILogger<FileServiceClient> logger)
    {
        _options = options.Value;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("FileService");
        _httpClient.BaseAddress = new Uri(_options.BaseUrl.TrimEnd('/') + "/");
        _httpClient.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
    }

    public async Task<string> GetFileContentAsync(
        Guid projectId,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting file content: project {ProjectId}, path {FilePath}", projectId, filePath);


        var fileTree = await GetFileTreeAsync(projectId, cancellationToken);
        var file = FindFileInTree(fileTree, filePath);

        if (file == null)
        {
            throw new FileNotFoundException($"File {filePath} not found in project {projectId}");
        }


        var downloadUrl = await GetFileDownloadUrlAsync(projectId, file.Id, cancellationToken);



        using var downloadClient = new HttpClient();
        downloadClient.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);

        var request = new HttpRequestMessage(HttpMethod.Get, downloadUrl);


        var response = await downloadClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Failed to download file from MinIO. Status: {Status}, Error: {Error}", 
                response.StatusCode, errorContent);
            throw new HttpRequestException($"Failed to download file: {response.StatusCode} - {errorContent}");
        }

        var content = await response.Content.ReadAsStringAsync(cancellationToken);



        if (content.Length > 0 && content[0] == '\ufeff')
        {
            content = content.Substring(1);
            _logger.LogDebug("Removed BOM from file content");
        }

        _logger.LogDebug("File content retrieved: {Length} bytes", content.Length);

        return content;
    }

    public async Task<IEnumerable<ProjectFile>> GetProjectFilesAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting project files: project {ProjectId}", projectId);

        var fileTree = await GetFileTreeAsync(projectId, cancellationToken);
        if (fileTree == null)
        {
            return Enumerable.Empty<ProjectFile>();
        }

        var files = FlattenFileTree(fileTree);
        _logger.LogDebug("Found {Count} files in project {ProjectId}", files.Count(), projectId);

        return files;
    }

    public async Task<FileTree?> GetFileTreeAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting file tree: project {ProjectId}", projectId);

        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/v1/projects/{projectId}/files/tree");
        AddAuthHeader(request);

        var response = await _httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            _logger.LogWarning("File tree not found for project {ProjectId}", projectId);
            return null;
        }

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var fileTreeDto = JsonSerializer.Deserialize<FileTreeDto>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (fileTreeDto == null)
        {
            return null;
        }

        return MapToFileTree(fileTreeDto);
    }

    private async Task<string> GetFileDownloadUrlAsync(
        Guid projectId,
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/v1/projects/{projectId}/files/{fileId}/download-url?expiresIn=300");
        AddAuthHeader(request);

        var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var downloadUrlDto = JsonSerializer.Deserialize<DownloadUrlDto>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (downloadUrlDto == null)
        {
            throw new InvalidOperationException("Failed to get download URL");
        }

        return downloadUrlDto.DownloadUrl;
    }

    private void AddAuthHeader(HttpRequestMessage request)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext?.Request.Headers.TryGetValue("Authorization", out var authHeader) == true)
        {
            request.Headers.Authorization = AuthenticationHeaderValue.Parse(authHeader.ToString());
        }
        else if (httpContext?.Request.Cookies.TryGetValue("access-token", out var token) == true)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }

    private ProjectFile? FindFileInTree(FileTree? tree, string filePath)
    {
        if (tree == null)
        {
            return null;
        }

        if (tree.FilePath.Equals(filePath, StringComparison.OrdinalIgnoreCase))
        {
            return new ProjectFile
            {
                Id = tree.Id,
                FileName = tree.FileName,
                FilePath = tree.FilePath,
                FileType = tree.FileType,
                FileSize = 0 
            };
        }

        if (tree.Children != null)
        {
            foreach (var child in tree.Children)
            {
                var found = FindFileInTree(child, filePath);
                if (found != null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    private List<ProjectFile> FlattenFileTree(FileTree tree)
    {
        var files = new List<ProjectFile>();

        if (tree.FileType != "directory")
        {
            files.Add(new ProjectFile
            {
                Id = tree.Id,
                FileName = tree.FileName,
                FilePath = tree.FilePath,
                FileType = tree.FileType,
                FileSize = 0
            });
        }

        if (tree.Children != null)
        {
            foreach (var child in tree.Children)
            {
                files.AddRange(FlattenFileTree(child));
            }
        }

        return files;
    }

    private FileTree MapToFileTree(FileTreeDto dto)
    {
        return new FileTree
        {
            Id = dto.Id,
            FileName = dto.FileName,
            FilePath = dto.FilePath,
            FileType = dto.FileType,
            Children = dto.Children?.Select(MapToFileTree).ToList()
        };
    }

    private class FileTreeDto
    {
        public Guid Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string? FileType { get; set; }
        public List<FileTreeDto>? Children { get; set; }
    }

    private class DownloadUrlDto
    {
        public string DownloadUrl { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }
}

