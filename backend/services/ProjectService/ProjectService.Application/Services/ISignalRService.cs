using Shared.Contracts.Events;

namespace ProjectService.Application.Services;

public interface ISignalRService
{
    Task SendProjectUpdatedAsync(ProjectUpdatedEvent @event);
    Task SendMemberAddedAsync(ProjectMemberAddedEvent @event);
    Task SendMemberRemovedAsync(ProjectMemberRemovedEvent @event);
    Task SendMemberRoleChangedAsync(ProjectMemberRoleChangedEvent @event);
    Task SendInviteStatusChangedAsync(Guid projectId, Guid inviteId, int status);
}

