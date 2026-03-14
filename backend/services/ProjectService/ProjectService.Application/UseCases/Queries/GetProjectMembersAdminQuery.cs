using MediatR;

namespace ProjectService.Application.UseCases.Queries;

public record GetProjectMembersAdminQuery(Guid ProjectId) : IRequest<List<AdminProjectMemberDto>>;

public record AdminProjectMemberDto(Guid Id, string Name, string Email);

