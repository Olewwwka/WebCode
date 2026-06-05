using ProjectService.API.Extensions;
using ProjectService.API.SignalR;
using ProjectService.Infrastructure;
using Shared.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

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
        Title = "Project Service API",
        Version = "v1",
        Description = "API for managing projects, members, and invites"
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

builder.Services.AddProjectServiceDbContext(builder.Configuration, builder.Environment);

builder.Services.AddProjectServices(builder.Configuration);

builder.Services.AddRabbitMQMessaging(builder.Configuration.GetSection("RabbitMQ"));

builder.Services.AddProjectSignalR(builder.Configuration);

builder.Services.AddProjectCaching(builder.Configuration);

builder.Services.AddProjectAuthorization(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ProjectServiceDbContext>();
    await dbContext.Database.MigrateAsync();

    if (!await ProjectsTableExistsAsync(dbContext))
    {
        await dbContext.Database.EnsureCreatedAsync();
    }
}

app.UseCorrelationId();
app.UseRequestLogging();
app.UseGlobalExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Project Service API v1");
        options.RoutePrefix = ""; 
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ProjectHub>("/hubs/project")
    .RequireAuthorization();
app.MapHub<CollaborationHub>("/hubs/collaboration")
    .RequireAuthorization();

app.Run();

static async Task<bool> ProjectsTableExistsAsync(ProjectServiceDbContext dbContext)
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
            WHERE table_schema = 'public' AND table_name = 'projects'
        );
        """;

    var result = await command.ExecuteScalarAsync();
    return result is true;
}
