using AutoMapper;
using IdentityService.Application.DTO;
using IdentityService.Application.UseCases.Queries;
using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Exceptions;
using MediatR;

namespace IdentityService.Application.UseCases.QueryHandlers
{
    public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserDto>
    {
        private readonly IMapper _mapper;
        private readonly IUsersRepository _usersRepository;
        public GetUserByIdQueryHandler(IMapper mapper, IUsersRepository usersRepository)
        {
            _mapper = mapper;
            _usersRepository = usersRepository;
        }

        public async Task<UserDto> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
        {
            var userEntity = await _usersRepository.GetByIdAsync(request.userId, cancellationToken);

            if (userEntity is null)
            {
                throw new NotFoundException($"User with id {request.userId} not found");
            }

            var user = _mapper.Map<UserDto>(userEntity);

            return user;
        }
    }
}
