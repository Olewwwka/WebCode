using System.Reflection;
using FileService.Application.Mappers;
using FileService.Application.Services;
using FileService.Core.Abstractions;
using FileService.Infrastructure.Repositories;
using FileService.Infrastructure.Services;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Messaging;

namespace FileService.API.Extensions;

public static class ServicesExtension
{
    public static IServiceCollection AddFileServices(this IServiceCollection services, IConfiguration? configuration = null)
    {
        services.AddScoped<IFileMetadataRepository, FileMetadataRepository>();
        services.AddScoped<IFileChangeHistoryRepository, FileChangeHistoryRepository>();
        services.AddSingleton<IProcessedEventsRepository, ProcessedEventsRepository>();

        services.AddScoped<IProjectPermissionService, ProjectPermissionService>();
        services.AddScoped<IMinIOService, MinIOService>();

        if (configuration != null)
        {
            services.Configure<ProjectServiceOptions>(configuration.GetSection(ProjectServiceOptions.SectionName));
        }

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Application.UseCases.Commands.GenerateUploadUrlCommand).Assembly));

        services.AddAutoMapper(cfg =>
        {
            cfg.AddProfile<FileProfile>();
        });

        services.AddValidatorsFromAssembly(typeof(Application.Validators.GenerateUploadUrlCommandValidator).Assembly);

        services.AddHttpClient("ProjectService", (serviceProvider, client) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var baseUrl = configuration.GetSection("ProjectService:BaseUrl").Value ?? "http://localhost:5074/api/v1/";
            if (!baseUrl.EndsWith("/"))
            {
                baseUrl += "/";
            }
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpContextAccessor();

        return services;
    }
}
