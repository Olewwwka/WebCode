using System.Reflection;
using FluentValidation;
using ProjectService.Application.Mappers;
using ProjectService.Application.Services;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Abstractions.Services;
using ProjectService.Infrastructure.Repositories;
using ProjectService.API.Services;
using Shared.Infrastructure.Messaging;

namespace ProjectService.API.Extensions;

public static class ServicesExtension
{
    public static IServiceCollection AddProjectServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IProjectMemberRepository, ProjectMemberRepository>();
        services.AddScoped<IProjectHistoryRepository, ProjectHistoryRepository>();
        services.AddScoped<IProjectInviteRepository, ProjectInviteRepository>();
        services.AddScoped<IProcessedEventsRepository, ProcessedEventsRepository>();

        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<ISignalRService, SignalRService>();
        services.AddScoped<ICacheService, CacheService>();


        services.AddHttpClient<IFileHistoryService, FileHistoryService>(client =>
        {
            client.BaseAddress = new Uri("http://localhost:5003/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        services.AddHttpClient<IProjectFileBootstrapService, ProjectFileBootstrapService>(client =>
        {
            client.BaseAddress = new Uri(configuration["FileService:BaseUrl"] ?? "http://localhost:5003/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });


        services.AddHttpClient("IdentityService", client =>
        {
            client.BaseAddress = new Uri("http://localhost:5001/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Application.UseCases.Commands.CreateProjectCommand).Assembly));

        services.AddAutoMapper(cfg =>
        {
            cfg.AddProfile<ProjectProfile>();
        });

        services.AddValidatorsFromAssembly(typeof(Application.Validators.CreateProjectCommandValidator).Assembly);

        services.AddSignalR();

        return services;
    }
}
