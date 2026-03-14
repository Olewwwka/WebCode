using FileService.Application.DTO;
using MediatR;

namespace FileService.Application.UseCases.Commands;

public record MoveFileCommand(
    Guid ProjectId,
    Guid FileId,
    Guid UserId,
    string NewPath
) : IRequest<FileMetadataDto>;


