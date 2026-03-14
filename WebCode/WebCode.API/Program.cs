using k8s;
using WebCode.Application.Abstractions;
using WebCode.API.Hubs;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "WebCode API",
        Version = "v1"
    });
});

// Добавляем SignalR
builder.Services.AddSignalR();

// Настраиваем CORS для SignalR
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
    
    // Дополнительная политика для локальной сети
    options.AddPolicy("AllowLocalNetwork", policy =>
    {
        policy.WithOrigins(
                "http://localhost:4200",
                "https://localhost:4200", 
                "http://10.213.213.151:4200",
                "https://10.213.213.151:4200",
                "http://10.213.213.115:4200",
                "https://10.213.213.115:4200"
              )
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

builder.Services.AddSingleton<IKuberService>(sp =>
{
    var config = KubernetesClientConfiguration.BuildConfigFromConfigFile(@"C:\Users\teffg\.kube\config");
    return new WebCode.Application.Services.KuberService(config);
});

var app = builder.Build();

app.UseCors("AllowLocalNetwork");

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "WebCode API v1");
});

app.MapControllers();

app.MapHub<IdeHub>("/ideHub");

app.Run();

