using FileService.Application.DTO;
using MediatR;

namespace FileService.Application.UseCases.Commands;

public record CompleteFileUploadCommand(
    Guid ProjectId,
    Guid FileId,
    Guid UserId,
    string MinIOObjectName,
    long FileSize,
    string? FileType,
    bool Overwrite = false
) : IRequest<FileMetadataDto>;


