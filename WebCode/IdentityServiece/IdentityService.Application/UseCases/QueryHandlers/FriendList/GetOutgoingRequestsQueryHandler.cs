using AutoMapper;
using IdentityService.Application.DTO;
using IdentityService.Application.UseCases.Queries.FriendList;
using IdentityService.Core.Abstractions.Repositories;
using MediatR;

namespace IdentityService.Application.UseCases.QueryHandlers.FriendList
{
    public class GetOutgoingRequestsQueryHandler : IRequestHandler<GetOutgoingRequestsQuery, List<UsersSideBarBarModel>>
    {
        private readonly IMapper _mapper;
        private readonly IUserFriendRepository _userFriendRepository;

        public GetOutgoingRequestsQueryHandler(IMapper mapper, IUserFriendRepository userFriendRepository)
        {
            _mapper = mapper;
            _userFriendRepository = userFriendRepository;
        }
        public async Task<List<UsersSideBarBarModel>> Handle(GetOutgoingRequestsQuery request, CancellationToken cancellationToken)
        {
            var friends = await _userFriendRepository.GetOutgoingRequests(request.UserId, cancellationToken);

            return _mapper.Map<List<UsersSideBarBarModel>>(friends, opt =>
            {
                opt.Items["CurrentUserId"] = request.UserId;
            });
        }
    }
}
