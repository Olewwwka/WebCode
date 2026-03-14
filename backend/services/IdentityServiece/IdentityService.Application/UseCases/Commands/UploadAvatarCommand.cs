using IdentityService.Application.DTO;
using MediatR;

namespace IdentityService.Application.UseCases.Commands
{
    public record UploadAvatarCommand(
         Stream FileStream,
         string FileName,
         long FileSize,
         Guid UserId
     ) : IRequest<UploadAvatarResponse>
    {
    }
}
