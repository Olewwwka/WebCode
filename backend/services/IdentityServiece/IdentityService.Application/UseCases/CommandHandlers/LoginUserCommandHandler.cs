using AutoMapper;
using IdentityService.Application.Contracts.Responses;
using IdentityService.Application.UseCases.Commands;
using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Abstractions.Services;
using IdentityService.Core.Exceptions;
using MediatR;

namespace IdentityService.Application.UseCases.CommandHandlers
{
    public class LoginUserCommandHandler : IRequestHandler<LoginUserCommand, AuthReponse>
    {
        private readonly IMapper _mapper;
        private readonly IUsersRepository _usersRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IAccessTokenService _accessTokenService;
        private readonly IRefreshTokenService _refreshTokenService;
        public LoginUserCommandHandler(IMapper mapper, 
            IUsersRepository usersRepository, 
            IPasswordHasher passwordHasher,
            IRefreshTokenService refreshTokenService,
            IAccessTokenService accessTokenService)
        {
            _mapper = mapper;
            _usersRepository = usersRepository;
            _passwordHasher = passwordHasher;
            _refreshTokenService = refreshTokenService;
            _accessTokenService = accessTokenService;
        }
        public async Task<AuthReponse> Handle(LoginUserCommand request, CancellationToken cancellationToken)
        {
            var existingUser = await _usersRepository.GetUserByEmailAsync(request.Email, cancellationToken);

            if(existingUser is null)
            {
                throw new UserNotFoundException($"User with email {request.Email} not found!");
            }

            var validationResult = _passwordHasher.VerifyPassword(request.Password, existingUser.PasswordHash);

            if(validationResult is false)
            {
                throw new InvalidCredentialsException("Invalid credentials!");
            }

            if (existingUser.IsBanned)
            {
                throw new UserBannedException(existingUser.BanReason ?? "Your account has been banned.");
            }

            var accessToken = _accessTokenService.GenerateAccessToken(existingUser.Id, existingUser.Name, existingUser.Email, existingUser.Role.Name);

            var refreshToken = _refreshTokenService.GenerateRefreshToken(existingUser.Id);

            await _refreshTokenService.SaveRefreshTokenAsync(refreshToken);

            var response = new AuthReponse(accessToken, refreshToken);

            return response;

        }
    }
}
