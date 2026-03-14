using System.Reflection;
using MediatR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RunnerService.API.SignalR;
using RunnerService.Application.Mappers;
using RunnerService.Application.UseCases.Commands;
using RunnerService.Core.Abstractions;
using RunnerService.Infrastructure.Repositories;
using RunnerService.Infrastructure.Services;

namespace RunnerService.API.Extensions;

public static class ServicesExtension
{
    public static IServiceCollection AddRunnerServices(this IServiceCollection services, IConfiguration configuration)
    {
        
        services.AddScoped<IExecutionJobRepository, ExecutionJobRepository>();

        
        services.AddScoped<IKubernetesService, KubernetesService>();
        services.Configure<KubernetesServiceOptions>(configuration.GetSection(KubernetesServiceOptions.SectionName));
        
        services.AddScoped<ISandboxService, SandboxService>();
        services.Configure<SandboxServiceOptions>(configuration.GetSection(SandboxServiceOptions.SectionName));

        
        services.AddHttpClient("FileService");
        services.AddHttpContextAccessor();
        services.AddScoped<IFileServiceClient, FileServiceClient>();
        services.Configure<FileServiceClientOptions>(configuration.GetSection(FileServiceClientOptions.SectionName));

        
        services.AddScoped<IPackageManagerDetector, PackageManagerDetector>();

        
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CreateExecutionJobCommand).Assembly));

        
        services.AddAutoMapper(cfg =>
        {
            cfg.AddProfile<ExecutionJobProfile>();
        });

        
        
        services.AddScoped<IHubContext<Hub>>(sp => 
            sp.GetRequiredService<IHubContext<SignalR.ExecutionHub>>());

        
        services.Configure<PodCleanupServiceOptions>(configuration.GetSection(PodCleanupServiceOptions.SectionName));
        services.AddHostedService<PodCleanupService>();

        return services;
    }
}

