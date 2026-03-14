using FileService.Application.DTO;
using MediatR;

namespace FileService.Application.UseCases.Queries;

public record GetFileMetadataQuery(
    Guid ProjectId,
    Guid FileId,
    Guid? UserId = null
) : IRequest<FileMetadataDto?>;


