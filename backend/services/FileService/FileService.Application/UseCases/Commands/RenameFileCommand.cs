using FileService.Application.DTO;
using MediatR;

namespace FileService.Application.UseCases.Commands;

public record RenameFileCommand(
    Guid ProjectId,
    Guid FileId,
    Guid UserId,
    string NewFileName
) : IRequest<FileMetadataDto>;


