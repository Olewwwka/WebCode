using WebCode.Application.DTO;

namespace WebCode.Application.Abstractions
{
    public interface IKuberService
    {
        Task<string> RunPodAsync(RunRequest runRequest, CancellationToken cancellationToken);
    }
}
