using AutoMapper;
using FileService.Application.DTO;
using FileService.Application.Services;
using FileService.Application.UseCases.Queries;
using FileService.Core.Abstractions;
using FileService.Core.Exceptions;
using MediatR;

namespace FileService.Application.UseCases.QueryHandlers;

public class GetProjectFilesQueryHandler : IRequestHandler<GetProjectFilesQuery, PagedResultDto<FileMetadataDto>>
{
    private readonly IProjectPermissionService _permissionService;
    private readonly IFileMetadataRepository _fileRepository;
    private readonly IMapper _mapper;

    public GetProjectFilesQueryHandler(
        IProjectPermissionService permissionService,
        IFileMetadataRepository fileRepository,
        IMapper mapper)
    {
        _permissionService = permissionService;
        _fileRepository = fileRepository;
        _mapper = mapper;
    }

    public async Task<PagedResultDto<FileMetadataDto>> Handle(GetProjectFilesQuery request, CancellationToken cancellationToken)
    {
        
        if (request.UserId.HasValue)
        {
            var canView = await _permissionService.CanViewFilesAsync(request.ProjectId, request.UserId.Value, cancellationToken);
            if (!canView)
            {
                throw new FileAccessDeniedException($"User {request.UserId} does not have permission to view files in project {request.ProjectId}");
            }
        }

        var paging = new PagingOptions
        {
            Page = request.Page,
            PageSize = request.Size
        };

        var result = await _fileRepository.GetByProjectIdAsync(
            request.ProjectId,
            request.Path,
            request.IncludeDeleted,
            paging,
            cancellationToken);

        return new PagedResultDto<FileMetadataDto>
        {
            Items = _mapper.Map<IEnumerable<FileMetadataDto>>(result.Items),
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize
        };
    }
}


