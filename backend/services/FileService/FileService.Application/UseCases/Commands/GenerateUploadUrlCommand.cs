using FileService.Application.DTO;
using MediatR;

namespace FileService.Application.UseCases.Commands;

public record GenerateUploadUrlCommand(
    Guid ProjectId,
    Guid UserId,
    string FileName,
    string FilePath,
    long FileSize,
    string? FileType,
    string ContentType,
    bool Overwrite = false
) : IRequest<PresignedUrlDto>;


