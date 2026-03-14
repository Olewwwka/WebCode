using FileService.Application.DTO;
using FileService.Application.Services;
using FileService.Application.UseCases.Queries;
using FileService.Core.Abstractions;
using FileService.Core.Entities;
using FileService.Core.Exceptions;
using MediatR;

namespace FileService.Application.UseCases.QueryHandlers;

public class GetFileTreeQueryHandler : IRequestHandler<GetFileTreeQuery, FileTreeDto?>
{
    private readonly IProjectPermissionService _permissionService;
    private readonly IFileMetadataRepository _fileRepository;

    public GetFileTreeQueryHandler(
        IProjectPermissionService permissionService,
        IFileMetadataRepository fileRepository)
    {
        _permissionService = permissionService;
        _fileRepository = fileRepository;
    }

    public async Task<FileTreeDto?> Handle(GetFileTreeQuery request, CancellationToken cancellationToken)
    {
        
        if (request.UserId.HasValue)
        {
            var canView = await _permissionService.CanViewFilesAsync(request.ProjectId, request.UserId.Value, cancellationToken);
            if (!canView)
            {
                throw new FileAccessDeniedException($"User {request.UserId} does not have permission to view files in project {request.ProjectId}");
            }
        }

        
        var allFiles = await _fileRepository.GetAllByProjectIdAsync(
            request.ProjectId,
            includeDeleted: false,
            cancellationToken);

        if (!allFiles.Any())
        {
            return null;
        }

        
        var files = allFiles.AsEnumerable();
        if (!string.IsNullOrEmpty(request.RootPath))
        {
            files = files.Where(f => f.FilePath.StartsWith(request.RootPath));
        }

        
        return BuildTree(files.ToList(), request.RootPath);
    }

    private FileTreeDto? BuildTree(List<FileMetadata> files, string? rootPath = null)
    {
        if (!files.Any())
        {
            return null;
        }

        
        var filteredFiles = files;
        if (!string.IsNullOrEmpty(rootPath))
        {
            filteredFiles = files.Where(f => f.FilePath.StartsWith(rootPath)).ToList();
            if (!filteredFiles.Any())
            {
                return null;
            }
        }

        
        var root = new FileTreeDto
        {
            Id = Guid.NewGuid(),
            FileName = string.IsNullOrEmpty(rootPath) ? "root" : Path.GetFileName(rootPath.TrimEnd('/')) ?? "root",
            FilePath = rootPath ?? "",
            FileType = null,
            FileSize = 0,
            Children = new List<FileTreeDto>()
        };

        
        var nodeMap = new Dictionary<string, FileTreeDto>();
        nodeMap[root.FilePath] = root;

        
        foreach (var file in filteredFiles.OrderBy(f => f.FilePath))
        {
            var filePath = file.FilePath;
            
            
            if (!string.IsNullOrEmpty(rootPath) && filePath.StartsWith(rootPath))
            {
                filePath = filePath.Substring(rootPath.Length).TrimStart('/');
            }

            var pathParts = filePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (pathParts.Length == 0)
            {
                continue;
            }

            var currentPath = root.FilePath;

            
            for (int i = 0; i < pathParts.Length - 1; i++)
            {
                var part = pathParts[i];
                var parentPath = currentPath;
                currentPath = string.IsNullOrEmpty(currentPath) || currentPath == root.FilePath
                    ? (string.IsNullOrEmpty(root.FilePath) ? part : $"{root.FilePath}/{part}")
                    : $"{currentPath}/{part}";

                if (!nodeMap.ContainsKey(currentPath))
                {
                    var folderNode = new FileTreeDto
                    {
                        Id = Guid.NewGuid(),
                        FileName = part,
                        FilePath = currentPath,
                        FileType = null,
                        FileSize = 0,
                        Children = new List<FileTreeDto>()
                    };

                    nodeMap[currentPath] = folderNode;

                    
                    if (nodeMap.ContainsKey(parentPath))
                    {
                        nodeMap[parentPath].Children ??= new List<FileTreeDto>();
                        nodeMap[parentPath].Children!.Add(folderNode);
                    }
                    else
                    {
                        root.Children ??= new List<FileTreeDto>();
                        root.Children!.Add(folderNode);
                    }
                }
            }

            
            var fileNode = new FileTreeDto
            {
                Id = file.Id,
                FileName = pathParts.Last(),
                FilePath = file.FilePath,
                FileType = file.FileType,
                FileSize = file.FileSize,
                Children = null
            };

            var fileParentPath = pathParts.Length > 1
                ? (string.IsNullOrEmpty(root.FilePath)
                    ? string.Join("/", pathParts.Take(pathParts.Length - 1))
                    : $"{root.FilePath}/{string.Join("/", pathParts.Take(pathParts.Length - 1))}")
                : root.FilePath;

            if (nodeMap.ContainsKey(fileParentPath))
            {
                nodeMap[fileParentPath].Children ??= new List<FileTreeDto>();
                nodeMap[fileParentPath].Children!.Add(fileNode);
            }
            else
            {
                root.Children ??= new List<FileTreeDto>();
                root.Children!.Add(fileNode);
            }
        }

        return root;
    }
}

