using FileService.Application.DTO;
using FileService.Core.Abstractions;
using MediatR;

namespace FileService.Application.UseCases.Queries;

public record GetProjectFilesQuery(
    Guid ProjectId,
    Guid? UserId = null,
    string? Path = null,
    bool IncludeDeleted = false,
    int Page = 1,
    int Size = 50
) : IRequest<PagedResultDto<FileMetadataDto>>;


