using IdentityService.Application.UseCases.Commands;
using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Exceptions;
using MediatR;

namespace IdentityService.Application.UseCases.CommandHandlers;

public class UpdateUserProfileCommandHandler : IRequestHandler<UpdateUserProfileCommand>
{
    private readonly IUsersRepository _usersRepository;

    public UpdateUserProfileCommandHandler(IUsersRepository usersRepository)
    {
        _usersRepository = usersRepository;
    }

    public async Task Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
    {
        var user = await _usersRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
        {
            throw new NotFoundException($"User with id {request.UserId} not found");
        }

        user.Name = request.Name;
        user.Email = request.Email;
        user.TelegramId = request.TelegramId;

        await _usersRepository.UpdateAsync(user, cancellationToken);
    }
}


