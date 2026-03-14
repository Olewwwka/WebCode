using AutoMapper;
using FileService.Application.DTO;
using FileService.Core.Entities;

namespace FileService.Application.Mappers;

public class FileProfile : Profile
{
    public FileProfile()
    {
        CreateMap<FileMetadata, FileMetadataDto>();
        
        CreateMap<FileMetadata, FileTreeDto>()
            .ForMember(dest => dest.Children, opt => opt.MapFrom(src => src.Children));
    }
}


