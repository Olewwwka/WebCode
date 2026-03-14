using IdentityService.Application.UseCases.Commands;
using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Abstractions.Services;
using IdentityService.Core.Exceptions;
using MediatR;

namespace IdentityService.Application.UseCases.CommandHandlers
{
    public class DeleteAvatarCommandHandler : IRequestHandler<DeleteAvatarCommand>
    {
        private readonly IUsersRepository _usersRepository;
        private readonly IFileService _fileService;

        public DeleteAvatarCommandHandler(
            IUsersRepository usersRepository,
            IFileService fileService)
        {
            _usersRepository = usersRepository;
            _fileService = fileService;
        }

        public async Task Handle(DeleteAvatarCommand request, CancellationToken cancellationToken)
        {
            var user = await _usersRepository.GetByIdAsync(request.UserId, cancellationToken);
            if (user == null)
            {
                throw new NotFoundException($"User with id {request.UserId} not found");
            }

            if (!string.IsNullOrEmpty(user.PhotoPath))
            {
                await _fileService.DeleteFileAsync(user.PhotoPath, cancellationToken);
                user.PhotoPath = string.Empty;
                await _usersRepository.UpdateAsync(user, cancellationToken);
            }
        }
    }
}
