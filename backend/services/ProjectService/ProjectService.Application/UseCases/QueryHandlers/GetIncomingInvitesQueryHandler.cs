using AutoMapper;
using MediatR;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Queries;
using ProjectService.Core.Abstractions;

namespace ProjectService.Application.UseCases.QueryHandlers;

public class GetIncomingInvitesQueryHandler : IRequestHandler<GetIncomingInvitesQuery, IEnumerable<ProjectInviteDto>>
{
    private readonly IMapper _mapper;
    private readonly IProjectInviteRepository _inviteRepository;

    public GetIncomingInvitesQueryHandler(
        IMapper mapper,
        IProjectInviteRepository inviteRepository)
    {
        _mapper = mapper;
        _inviteRepository = inviteRepository;
    }

    public async Task<IEnumerable<ProjectInviteDto>> Handle(GetIncomingInvitesQuery request, CancellationToken cancellationToken)
    {
        var invites = await _inviteRepository.GetIncomingInvitesAsync(request.UserId, request.UserEmail, cancellationToken);
        return _mapper.Map<IEnumerable<ProjectInviteDto>>(invites);
    }
}

