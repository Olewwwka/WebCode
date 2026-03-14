using AutoMapper;
using FileService.Application.DTO;
using FileService.Application.Services;
using FileService.Application.UseCases.Queries;
using FileService.Core.Abstractions;
using FileService.Core.Exceptions;
using MediatR;

namespace FileService.Application.UseCases.QueryHandlers;

public class GetFileMetadataQueryHandler : IRequestHandler<GetFileMetadataQuery, FileMetadataDto?>
{
    private readonly IProjectPermissionService _permissionService;
    private readonly IFileMetadataRepository _fileRepository;
    private readonly IMapper _mapper;

    public GetFileMetadataQueryHandler(
        IProjectPermissionService permissionService,
        IFileMetadataRepository fileRepository,
        IMapper mapper)
    {
        _permissionService = permissionService;
        _fileRepository = fileRepository;
        _mapper = mapper;
    }

    public async Task<FileMetadataDto?> Handle(GetFileMetadataQuery request, CancellationToken cancellationToken)
    {
        
        if (request.UserId.HasValue)
        {
            var canView = await _permissionService.CanViewFilesAsync(request.ProjectId, request.UserId.Value, cancellationToken);
            if (!canView)
            {
                throw new FileAccessDeniedException($"User {request.UserId} does not have permission to view files in project {request.ProjectId}");
            }
        }

        var file = await _fileRepository.GetByIdAsync(request.FileId, includeDeleted: false, cancellationToken);
        if (file == null)
        {
            return null;
        }

        return _mapper.Map<FileMetadataDto>(file);
    }
}


