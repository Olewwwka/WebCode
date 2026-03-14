using AutoMapper;
using MediatR;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Queries;
using ProjectService.Core.Abstractions;

namespace ProjectService.Application.UseCases.QueryHandlers;

public class GetOutgoingInvitesQueryHandler : IRequestHandler<GetOutgoingInvitesQuery, IEnumerable<ProjectInviteDto>>
{
    private readonly IMapper _mapper;
    private readonly IProjectInviteRepository _inviteRepository;

    public GetOutgoingInvitesQueryHandler(
        IMapper mapper,
        IProjectInviteRepository inviteRepository)
    {
        _mapper = mapper;
        _inviteRepository = inviteRepository;
    }

    public async Task<IEnumerable<ProjectInviteDto>> Handle(GetOutgoingInvitesQuery request, CancellationToken cancellationToken)
    {
        var invites = await _inviteRepository.GetOutgoingInvitesAsync(request.UserId, request.ProjectId, cancellationToken);
        return _mapper.Map<IEnumerable<ProjectInviteDto>>(invites);
    }
}


