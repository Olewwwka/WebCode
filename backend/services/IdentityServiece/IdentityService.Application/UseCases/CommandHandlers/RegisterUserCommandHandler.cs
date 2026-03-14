using AutoMapper;
using IdentityService.Application.Contracts.Responses;
using IdentityService.Application.UseCases.Commands;
using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Abstractions.Services;
using IdentityService.Core.Constants;
using IdentityService.Core.Entities;
using IdentityService.Core.Exceptions;
using MediatR;

namespace IdentityService.Application.UseCases.CommandHandlers
{
    public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, AuthReponse>
    {
        private readonly IMapper _mapper;
        private readonly IUsersRepository _usersRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IRolesRepository _rolesRepository;
        private readonly IAccessTokenService _accessTokenService;
        private readonly IRefreshTokenService _refreshTokenService;
        public RegisterUserCommandHandler(IMapper mapper, 
            IUsersRepository usersRepository, 
            IPasswordHasher passwordHasher,
            IRolesRepository rolesRepository,
            IAccessTokenService accessTokenService,
            IRefreshTokenService refreshTokenService)
        {
            _mapper = mapper;
            _usersRepository = usersRepository;
            _passwordHasher = passwordHasher;
            _rolesRepository = rolesRepository;
            _accessTokenService = accessTokenService;
            _refreshTokenService = refreshTokenService;
        }
        public async Task<AuthReponse> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
        {
            var existingUser = await _usersRepository.GetUserByEmailAsync(request.Email, cancellationToken);

            if(existingUser is not null)
            {
                throw new UserAlreadyExistsException($"User with email {request.Email} already exists!");
            }

            var userEntity = _mapper.Map<UserEntity>(request);

            var userRole = await _rolesRepository.GetRoleByNameAsync(RolesConstants.UserRole, cancellationToken);

            userEntity.RoleId = userRole.Id;
            userEntity.PasswordHash = _passwordHasher.HashPassword(request.Password);

            await _usersRepository.AddAsync(userEntity, cancellationToken);

            var accessToken = _accessTokenService.GenerateAccessToken(userEntity.Id, userEntity.Name, userEntity.Email, userEntity.Role.Name);
            var refreshToken = _refreshTokenService.GenerateRefreshToken(userEntity.Id);

            await _refreshTokenService.SaveRefreshTokenAsync(refreshToken);

            var response = new AuthReponse(accessToken, refreshToken);

            return response;
        }
    }
}
