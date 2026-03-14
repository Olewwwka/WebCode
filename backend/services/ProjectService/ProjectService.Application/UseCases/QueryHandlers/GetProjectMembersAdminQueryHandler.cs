using MediatR;
using ProjectService.Application.UseCases.Queries;
using ProjectService.Core.Abstractions;
using System.Net.Http.Json;

namespace ProjectService.Application.UseCases.QueryHandlers;

public class GetProjectMembersAdminQueryHandler : IRequestHandler<GetProjectMembersAdminQuery, List<AdminProjectMemberDto>>
{
    private readonly IProjectMemberRepository _memberRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly HttpClient _httpClient;

    public GetProjectMembersAdminQueryHandler(
        IProjectMemberRepository memberRepository,
        IProjectRepository projectRepository,
        IHttpClientFactory httpClientFactory)
    {
        _memberRepository = memberRepository;
        _projectRepository = projectRepository;
        _httpClient = httpClientFactory.CreateClient("IdentityService");
    }

    public async Task<List<AdminProjectMemberDto>> Handle(GetProjectMembersAdminQuery request, CancellationToken cancellationToken)
    {
        var members = await _memberRepository.GetByProjectIdAsync(request.ProjectId, cancellationToken);
        var project = await _projectRepository.GetByIdAsync(request.ProjectId, false, cancellationToken);

        var userIds = members.Select(m => m.UserId).ToList();

        if (project != null && !userIds.Contains(project.OwnerId))
        {
            userIds.Add(project.OwnerId);
        }

        var result = new List<AdminProjectMemberDto>();
        foreach (var userId in userIds)
        {
            try
            {
                var response = await _httpClient.GetAsync($"api/users/{userId}", cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    var user = await response.Content.ReadFromJsonAsync<UserInfoDto>(cancellationToken: cancellationToken);
                    if (user != null)
                    {
                        result.Add(new AdminProjectMemberDto(user.Id, user.Name, user.Email));
                    }
                }
            }
            catch
            {
                result.Add(new AdminProjectMemberDto(userId, $"User {userId}", ""));
            }
        }

        return result;
    }
}

public record UserInfoDto(Guid Id, string Name, string Email);
