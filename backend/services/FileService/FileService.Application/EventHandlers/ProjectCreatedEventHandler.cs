using FileService.Application.UseCases.Commands;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;
using System.Text.Json;

namespace FileService.Application.EventHandlers;

public class ProjectCreatedEventHandler
{
    public static async Task Handle(
        EventEnvelope envelope,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<ProjectCreatedEventHandler>>();
        var eventFactory = scope.ServiceProvider.GetRequiredService<IEventFactory>();

        
        var @event = eventFactory.CreateEvent(envelope.Type, JsonSerializer.Serialize(envelope.Payload)) as ProjectCreatedEvent;
        
        if (@event == null)
        {
            logger.LogWarning("Received invalid ProjectCreatedEvent or failed to deserialize");
            return;
        }

        logger.LogInformation("Handling ProjectCreatedEvent for project {ProjectId}, language: {Language}", 
            @event.ProjectId, @event.Language);

        try
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var command = new CreateInitialProjectFilesCommand(
                @event.ProjectId,
                @event.OwnerId,
                @event.Language);

            await mediator.Send(command, cancellationToken);

            logger.LogInformation("Successfully created initial files for project {ProjectId}", @event.ProjectId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create initial files for project {ProjectId}", @event.ProjectId);
            
        }
    }
}

