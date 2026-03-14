using AutoMapper;
using IdentityService.Application.DTO;
using IdentityService.Application.UseCases.Queries.FriendList;
using IdentityService.Core.Abstractions.Repositories;
using MediatR;

namespace IdentityService.Application.UseCases.QueryHandlers.FriendList
{
    public class GetIncomingRequestsQueryHandler : IRequestHandler<GetIncomingRequestsQuery, List<UsersSideBarBarModel>>
    {
        private readonly IMapper _mapper;
        private readonly IUserFriendRepository _userFriendRepository;

        public GetIncomingRequestsQueryHandler(IMapper mapper, IUserFriendRepository userFriendRepository)
        {
            _mapper = mapper;
            _userFriendRepository = userFriendRepository;
        }
        public async Task<List<UsersSideBarBarModel>> Handle(GetIncomingRequestsQuery request, CancellationToken cancellationToken)
        {
            var friends = await _userFriendRepository.GetIncomingRequests(request.UserId, cancellationToken);

            return _mapper.Map<List<UsersSideBarBarModel>>(friends, opt =>
            {
                opt.Items["CurrentUserId"] = request.UserId;
            });
        }
    }
}
