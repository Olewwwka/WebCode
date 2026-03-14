using MediatR;

namespace FileService.Application.UseCases.Commands;

public record DeleteFileCommand(
    Guid ProjectId,
    Guid FileId,
    Guid UserId,
    bool Permanent = false
) : IRequest;


