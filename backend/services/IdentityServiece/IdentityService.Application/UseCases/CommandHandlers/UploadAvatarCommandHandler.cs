using IdentityService.Application.DTO;
using IdentityService.Application.UseCases.Commands;
using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Abstractions.Services;
using IdentityService.Core.Exceptions;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace IdentityService.Application.UseCases.CommandHandlers
{
    public class UploadAvatarCommandHandler : IRequestHandler<UploadAvatarCommand, UploadAvatarResponse>
    {
        private readonly IUsersRepository _usersRepository;
        private readonly IFileService _fileService;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private const long MaxFileSize = 5 * 1024 * 1024;

        public UploadAvatarCommandHandler(
            IUsersRepository usersRepository,
            IFileService fileService)
        {
            _usersRepository = usersRepository;
            _fileService = fileService;
        }

        public async Task<UploadAvatarResponse> Handle(UploadAvatarCommand request, CancellationToken cancellationToken)
        {
            var fileExtension = Path.GetExtension(request.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(fileExtension))
            {
                throw new ValidationException("Invalid file type. Allowed: jpg, jpeg, png, gif, webp");
            }

            if (request.FileSize > MaxFileSize)
            {
                throw new ValidationException("File size exceeds 5MB limit");
            }

            var user = await _usersRepository.GetByIdAsync(request.UserId, cancellationToken);
            if (user == null)
            {
                throw new NotFoundException($"User with id {request.UserId} not found");
            }

            if (!string.IsNullOrEmpty(user.PhotoPath))
            {
                await _fileService.DeleteFileAsync(user.PhotoPath, cancellationToken);
            }

            var photoPath = await _fileService.SaveAvatarAsync(
                request.FileStream,
                request.FileName,
                request.UserId,
                cancellationToken);

            user.PhotoPath = photoPath;
            await _usersRepository.UpdateAsync(user, cancellationToken);

            return new UploadAvatarResponse(photoPath);
        }
    }
}
