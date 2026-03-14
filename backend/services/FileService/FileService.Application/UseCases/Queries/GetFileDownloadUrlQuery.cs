using FileService.Application.DTO;
using MediatR;

namespace FileService.Application.UseCases.Queries;

public record GetFileDownloadUrlQuery(
    Guid ProjectId,
    Guid FileId,
    Guid UserId,
    int ExpiresInSeconds = 60
) : IRequest<DownloadUrlDto>;


