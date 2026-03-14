using MediatR;

namespace FileService.Application.UseCases.Commands;

public record CreateInitialProjectFilesCommand(
    Guid ProjectId,
    Guid OwnerId,
    string Language
) : IRequest;

