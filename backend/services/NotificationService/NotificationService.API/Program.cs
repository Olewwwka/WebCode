using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using NotificationService.API.SignalR;
using NotificationService.Application.Services;
using NotificationService.Infrastructure;
using NotificationService.Infrastructure.Repositories;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;
using System.Text;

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
        policy.WithOrigins("http://127.0.0.1:5500", "http://localhost:5500", "http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Notification Service API",
        Version = "v1",
        Description = "API for managing notifications"
    });

    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<NotificationServiceDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IProcessedEventsRepository, ProcessedEventsRepository>();

builder.Services.AddScoped<INotificationService, NotificationService.Application.Services.NotificationService>();
builder.Services.AddScoped<NotificationService.Application.Services.INotificationHubClient, NotificationService.API.SignalR.NotificationHubClient>();

builder.Services.AddSingleton<NotificationService.Application.Services.ITelegramService, NotificationService.Application.Services.TelegramService>();

builder.Services.AddHttpClient<NotificationService.Application.Services.IUserService, NotificationService.Application.Services.UserService>();

builder.Services.AddSingleton<NotificationService.Application.Services.NotificationEventProcessor>();

builder.Services.AddRabbitMQMessaging(builder.Configuration.GetSection("RabbitMQ"));

builder.Services.AddSignalR();

var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
        };

        
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/notifications"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddEventConsumer(
    queueName: "notification-service-chat-events",
    serviceName: "NotificationService",
    exchange: Exchanges.ChatEvents,
    routingKeyPattern: "*");

builder.Services.AddEventConsumer(
    queueName: "notification-service-project-events",
    serviceName: "NotificationService",
    exchange: Exchanges.ProjectEvents,
    routingKeyPattern: "#"); 

builder.Services.AddEventConsumer(
    queueName: "notification-service-friend-events",
    serviceName: "NotificationService",
    exchange: Exchanges.FriendEvents,
    routingKeyPattern: "#"); 

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<NotificationServiceDbContext>();
    dbContext.Database.Migrate();
}

app.UseCors();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Notification Service API v1");
        options.RoutePrefix = "";
    });
}

app.UseAuthentication();
app.UseAuthorization();

var registry = app.Services.GetRequiredService<IEventConsumerRegistry>();
var eventProcessor = app.Services.GetRequiredService<NotificationService.Application.Services.NotificationEventProcessor>();

registry.RegisterHandler<ChatMessageSentEvent>(EventTypes.ChatMessageSent, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<ChatMessageMentionedEvent>(EventTypes.ChatMessageMentioned, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<ChatThreadReplyEvent>(EventTypes.ChatThreadReply, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<ChatMemberInvitedEvent>(EventTypes.ChatMemberInvited, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<ChatMemberRemovedEvent>(EventTypes.ChatMemberRemoved, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<ProjectInvitationCreatedEvent>(EventTypes.ProjectInvitationCreated, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<ProjectInvitationAcceptedEvent>(EventTypes.ProjectInvitationAccepted, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<ProjectInvitationDeclinedEvent>(EventTypes.ProjectInvitationDeclined, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<FriendRequestSentEvent>(EventTypes.FriendRequestSent, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<FriendRequestAcceptedEvent>(EventTypes.FriendRequestAccepted, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<FriendRequestDeclinedEvent>(EventTypes.FriendRequestDeclined, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<ProjectMemberAddedEvent>(EventTypes.ProjectMemberAdded, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<ProjectMemberRemovedEvent>(EventTypes.ProjectMemberRemoved, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<ProjectMemberRoleChangedEvent>(EventTypes.ProjectMemberRoleChanged, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

registry.RegisterHandler<ProjectBroadcastNotificationEvent>(EventTypes.ProjectBroadcastNotification, async (envelope, ct) =>
{
    await eventProcessor.ProcessEventAsync(envelope, ct);
});

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications")
    .RequireAuthorization();

app.Run();
