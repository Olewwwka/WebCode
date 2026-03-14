using AutoMapper;
using RunnerService.Application.DTO;
using RunnerService.Core.Entities;
using RunnerService.Core.Enums;

namespace RunnerService.Application.Mappers;

public class ExecutionJobProfile : Profile
{
    public ExecutionJobProfile()
    {
        CreateMap<ExecutionJob, ExecutionJobDto>()
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Status == JobStatus.Pending ? src.Code : null));
    }
}

