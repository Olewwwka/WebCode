using FileService.Application.DTO;
using MediatR;

namespace FileService.Application.UseCases.Queries;

public record GetFileTreeQuery(
    Guid ProjectId,
    Guid? UserId = null,
    string? RootPath = null
) : IRequest<FileTreeDto?>;


