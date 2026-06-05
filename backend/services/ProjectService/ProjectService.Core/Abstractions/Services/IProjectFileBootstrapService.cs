namespace ProjectService.Core.Abstractions.Services;

public interface IProjectFileBootstrapService
{
    Task CreateInitialFilesAsync(Guid projectId, Guid ownerId, string language, CancellationToken cancellationToken = default);
}
