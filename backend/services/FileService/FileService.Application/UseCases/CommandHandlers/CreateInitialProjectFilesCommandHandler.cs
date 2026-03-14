using FileService.Application.Services;
using FileService.Application.UseCases.Commands;
using FileService.Core.Abstractions;
using FileService.Core.Entities;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Text;

namespace FileService.Application.UseCases.CommandHandlers;

public class CreateInitialProjectFilesCommandHandler : IRequestHandler<CreateInitialProjectFilesCommand>
{
    private readonly IFileMetadataRepository _fileRepository;
    private readonly IMinIOService _minioService;
    private readonly ILogger<CreateInitialProjectFilesCommandHandler> _logger;

    public CreateInitialProjectFilesCommandHandler(
        IFileMetadataRepository fileRepository,
        IMinIOService minioService,
        ILogger<CreateInitialProjectFilesCommandHandler> logger)
    {
        _fileRepository = fileRepository;
        _minioService = minioService;
        _logger = logger;
    }

    public async Task Handle(CreateInitialProjectFilesCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Creating initial files for project {ProjectId}, language: {Language}", 
            request.ProjectId, request.Language);

        var files = GetInitialFilesForLanguage(request.Language);

        foreach (var file in files)
        {
            try
            {
                await CreateFileAsync(
                    request.ProjectId,
                    request.OwnerId,
                    file.FileName,
                    file.FilePath,
                    file.Content,
                    file.ContentType,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create initial file {FilePath} for project {ProjectId}", 
                    file.FilePath, request.ProjectId);
                
            }
        }

        _logger.LogInformation("Created {Count} initial files for project {ProjectId}", 
            files.Count, request.ProjectId);
    }

    private async Task CreateFileAsync(
        Guid projectId,
        Guid ownerId,
        string fileName,
        string filePath,
        string content,
        string contentType,
        CancellationToken cancellationToken)
    {
        var fileId = Guid.NewGuid();
        var minioObjectName = $"projects/{projectId}/files/{filePath}";
        
        var utf8WithoutBom = new UTF8Encoding(false);
        var contentBytes = utf8WithoutBom.GetBytes(content);
        var contentStream = new MemoryStream(contentBytes);

        
        await _minioService.PutObjectAsync(
            minioObjectName,
            contentStream,
            contentType,
            contentBytes.Length,
            cancellationToken);

        
        var fileMetadata = new FileMetadata
        {
            Id = fileId,
            ProjectId = projectId,
            FileName = fileName,
            FilePath = filePath,
            MinIOObjectName = minioObjectName,
            FileType = contentType,
            FileSize = contentBytes.Length,
            UploadedBy = ownerId,
            UploadedAt = DateTime.UtcNow,
            LastModifiedAt = DateTime.UtcNow
        };

        await _fileRepository.AddAsync(fileMetadata, cancellationToken);

        _logger.LogDebug("Created initial file: {FilePath} for project {ProjectId}", filePath, projectId);
    }

    private static List<InitialFile> GetInitialFilesForLanguage(string language)
    {
        return language.ToLowerInvariant() switch
        {
            "csharp" => new List<InitialFile>
            {
                new InitialFile
                {
                    FileName = "Program.cs",
                    FilePath = "Program.cs",
                    Content = @"using System;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine(""Hello, World!"");
    }
}",
                    ContentType = "text/plain"
                }
            },
            "nodejs" => new List<InitialFile>
            {
                new InitialFile
                {
                    FileName = "index.js",
                    FilePath = "index.js",
                    Content = @"console.log('Hello, World!');",
                    ContentType = "text/plain"
                }
            },
            "java" => new List<InitialFile>
            {
                new InitialFile
                {
                    FileName = "Main.java",
                    FilePath = "Main.java",
                    Content = @"public class Main {
    public static void main(String[] args) {
        System.out.println(""Hello, World!"");
    }
}",
                    ContentType = "text/plain"
                }
            },
            "cplus" or "cpp" => new List<InitialFile>
            {
                new InitialFile
                {
                    FileName = "main.cpp",
                    FilePath = "main.cpp",
                    Content = @"#include <iostream>

int main() {
    std::cout << ""Hello, World!"" << std::endl;
    return 0;
}",
                    ContentType = "text/plain"
                }
            },
            "python" => new List<InitialFile>
            {
                new InitialFile
                {
                    FileName = "main.py",
                    FilePath = "main.py",
                    Content = @"print(""Hello, World!"")",
                    ContentType = "text/plain"
                }
            },
            "go" => new List<InitialFile>
            {
                new InitialFile
                {
                    FileName = "main.go",
                    FilePath = "main.go",
                    Content = @"package main

import ""fmt""

func main() {
    fmt.Println(""Hello, World!"")
}",
                    ContentType = "text/plain"
                }
            },
            "rust" => new List<InitialFile>
            {
                new InitialFile
                {
                    FileName = "main.rs",
                    FilePath = "main.rs",
                    Content = @"fn main() {
    println!(""Hello, World!"");
}",
                    ContentType = "text/plain"
                }
            },
            _ => new List<InitialFile>() 
        };
    }

    private class InitialFile
    {
        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string ContentType { get; set; } = "text/plain";
    }
}

