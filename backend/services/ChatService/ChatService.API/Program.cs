using ChatService.API.Extensions;
using ChatService.API.Hubs;
using ChatService.BLL.Extensions;
using ChatService.BLL.Services;
using ChatService.DAL.Extensions;
using ChatService.DAL.Persistence;
using ChatService.DAL.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

#if DEBUG
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    EnvironmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? Environments.Development
});
#else
var builder = WebApplication.CreateBuilder(args);
#endif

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
    var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

    if (!await TableExistsAsync(db, "Conversations"))
    {
        await db.Database.MigrateAsync();
    }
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

static async Task<bool> TableExistsAsync(ChatDbContext dbContext, string tableName)
{
    await using var connection = dbContext.Database.GetDbConnection();

    if (connection.State != System.Data.ConnectionState.Open)
    {
        await connection.OpenAsync();
    }

    await using var command = connection.CreateCommand();
    command.CommandText = """
        SELECT EXISTS (
            SELECT 1
            FROM information_schema.tables
            WHERE table_schema = 'public' AND lower(table_name) = lower(@tableName)
        );
        """;

    var parameter = command.CreateParameter();
    parameter.ParameterName = "tableName";
    parameter.Value = tableName;
    command.Parameters.Add(parameter);

    var result = await command.ExecuteScalarAsync();
    return result is true;
}
