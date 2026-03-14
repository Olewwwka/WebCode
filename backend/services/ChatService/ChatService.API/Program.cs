using ChatService.API.Extensions;
using ChatService.API.Hubs;
using ChatService.BLL.Extensions;
using ChatService.BLL.Services;
using ChatService.DAL.Extensions;
using ChatService.DAL.Persistence.Repositories;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://127.0.0.1:4200", "http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddChatDal(builder.Configuration, builder.Environment);
builder.Services.AddChatBll();
builder.Services.AddRabbitMQMessaging(builder.Configuration.GetSection("RabbitMQ"));
builder.Services.AddChatAuthorization(builder.Configuration);
builder.Services.AddEventConsumer(QueueConfigurations.ChatServiceProjectEvents);
builder.Services.AddSignalR();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ChatService.DAL.Persistence.ChatDbContext>();
    await db.Database.EnsureCreatedAsync();
}

var scopeFactory = app.Services.GetRequiredService<IServiceScopeFactory>();
var registry = app.Services.GetRequiredService<IEventConsumerRegistry>();
registry.RegisterHandler<ProjectCreatedEvent>(
    EventTypes.ProjectCreated,
    async (envelope, ct) =>
    {
        using var scope = scopeFactory.CreateScope();
        var chatService = scope.ServiceProvider.GetRequiredService<IChatApplicationService>();
        if (envelope.Payload is ProjectCreatedEvent payload)
        {
            await chatService.EnsureProjectChatAsync(payload.ProjectId, new[] { payload.OwnerId }, ct);
        }
    });

registry.RegisterHandler<ProjectMemberAddedEvent>(
    EventTypes.ProjectMemberAdded,
    async (envelope, ct) =>
    {
        using var scope = scopeFactory.CreateScope();
        var chatService = scope.ServiceProvider.GetRequiredService<IChatApplicationService>();
        if (envelope.Payload is ProjectMemberAddedEvent payload)
        {
            await chatService.EnsureProjectChatAsync(payload.ProjectId, new[] { payload.UserId }, ct);
        }
    });

registry.RegisterHandler<ProjectMemberRemovedEvent>(
    EventTypes.ProjectMemberRemoved,
    async (envelope, ct) =>
    {
        using var scope = scopeFactory.CreateScope();
        var participants = scope.ServiceProvider.GetRequiredService<IParticipantRepository>();
        var conversations = scope.ServiceProvider.GetRequiredService<IConversationRepository>();

        if (envelope.Payload is ProjectMemberRemovedEvent payload)
        {
            var conversation = await conversations.GetProjectConversationAsync(payload.ProjectId, ct);
            if (conversation == null)
            {
                return;
            }

            var participant = await participants.GetAsync(conversation.Id, payload.UserId, ct);
            if (participant != null)
            {
                await participants.RemoveAsync(participant, ct);
            }
        }
    });

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat")
    .RequireAuthorization();

app.Run();
