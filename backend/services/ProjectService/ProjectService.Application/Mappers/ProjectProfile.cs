using AutoMapper;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Entities;

namespace ProjectService.Application.Mappers;

public class ProjectProfile : Profile
{
    public ProjectProfile()
    {
        CreateMap<Project, ProjectDto>();
        CreateMap<ProjectMember, ProjectMemberDto>();
        CreateMap<ProjectHistory, ProjectHistoryDto>();
        CreateMap<ProjectInvite, ProjectInviteDto>();
        CreateMap<PagedResult<Project>, PagedResultDto<ProjectDto>>();

        CreateMap<CreateProjectCommand, Project>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => Guid.NewGuid()))
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
            .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => false))
            .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
            .ForMember(dest => dest.Files, opt => opt.Ignore())
            .ForMember(dest => dest.Members, opt => opt.Ignore())
            .ForMember(dest => dest.History, opt => opt.Ignore())
            .ForMember(dest => dest.Invites, opt => opt.Ignore());
    }
}

