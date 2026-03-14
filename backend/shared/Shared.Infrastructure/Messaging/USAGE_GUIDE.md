# Руководство по использованию RabbitMQ брокера в микросервисах

## Основные классы и их назначение

### 1. Для ПУБЛИКАЦИИ событий

#### `IEventPublisher` (интерфейс)
**Назначение**: Публикация событий в RabbitMQ

**Использование**: Инжектируется в сервисы, которые создают события (ProjectService, FileService, SubscriptionService)

**Методы**:
- `PublishAsync(IEvent @event, CancellationToken)` - автоматически определяет exchange и routing key
- `PublishAsync(IEvent @event, string exchange, string routingKey, CancellationToken)` - явное указание

---

### 2. Для ПОТРЕБЛЕНИЯ событий

#### `RabbitMQEventConsumer` (фоновый сервис)
**Назначение**: Потребляет события из очереди RabbitMQ

**Использование**: Регистрируется через `AddEventConsumer()` в Program.cs

**Особенности**:
- Работает в фоне (BackgroundService)
- Автоматически создает очередь и DLQ
- Проверяет идемпотентность через `IProcessedEventsRepository`
- Вызывает зарегистрированные обработчики

#### `IEventConsumerRegistry` (реестр обработчиков)
**Назначение**: Хранит обработчики событий по типам

**Использование**: Регистрируется автоматически, используется через `RegisterEventHandler()`

---

### 3. Для ИДЕМПОТЕНТНОСТИ

#### `IProcessedEventsRepository` (интерфейс)
**Назначение**: Проверка и сохранение обработанных событий

**Использование**: Нужно реализовать в каждом сервисе, который потребляет события

**Методы**:
- `IsProcessedAsync(eventId, serviceName)` - проверка, было ли событие обработано
- `MarkAsProcessedAsync(eventId, serviceName)` - отметка события как обработанного

**Требования**: 
- Реализовать в Infrastructure слое сервиса
- Использовать таблицу `processed_events` (SQL скрипт в `SqlScripts/CreateProcessedEventsTable.sql`)

---

## Примеры использования

### Пример 1: ProjectService (ПУБЛИКАЦИЯ событий)

#### 1. Настройка в Program.cs

```csharp
using Shared.Infrastructure.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Добавляем RabbitMQ инфраструктуру
builder.Services.AddRabbitMQMessaging(builder.Configuration);

// ... остальные сервисы
```

#### 2. appsettings.json

```json
{
  "RabbitMQ": {
    "HostName": "localhost",
    "Port": 5672,
    "UserName": "guest",
    "Password": "guest",
    "VirtualHost": "/"
  }
}
```

#### 3. Использование в UseCase/Service

```csharp
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

public class CreateProjectUseCase
{
    private readonly IProjectRepository _projectRepository;
    private readonly IEventPublisher _eventPublisher; // Инжектим publisher

    public CreateProjectUseCase(
        IProjectRepository projectRepository,
        IEventPublisher eventPublisher)
    {
        _projectRepository = projectRepository;
        _eventPublisher = eventPublisher;
    }

    public async Task<Project> ExecuteAsync(CreateProjectRequest request)
    {
        // 1. Сохраняем проект в БД
        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            OwnerId = request.OwnerId,
            // ...
        };

        await _projectRepository.CreateAsync(project);

        // 2. Публикуем событие
        var @event = new ProjectCreatedEvent
        {
            ProjectId = project.Id,
            OwnerId = project.OwnerId,
            Name = project.Name,
            Language = project.Language,
            IsPublic = project.IsPublic,
            CreatedAt = project.CreatedAt
        };

        // Автоматически определит exchange и routing key
        await _eventPublisher.PublishAsync(@event);

        return project;
    }
}
```

---

### Пример 2: FileService (ПОТРЕБЛЕНИЕ событий)

#### 1. Настройка в Program.cs

```csharp
using Shared.Infrastructure.Messaging;
using Shared.Contracts.Events;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Добавляем RabbitMQ инфраструктуру
builder.Services.AddRabbitMQMessaging(builder.Configuration);

// Реализуем IProcessedEventsRepository (пример для EF Core)
builder.Services.AddScoped<IProcessedEventsRepository, ProcessedEventsRepository>();

// Добавляем consumer для событий проектов
builder.Services.AddEventConsumer(QueueConfigurations.FileServiceProjectEvents);

// Регистрируем обработчики событий
builder.Services.RegisterEventHandler<ProjectCreatedEvent>(
    EventTypes.ProjectCreated,
    async (envelope, ct) =>
    {
        // Десериализуем payload
        var payload = JsonSerializer.Deserialize<ProjectCreatedEvent>(
            JsonSerializer.Serialize(envelope.Payload),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (payload != null)
        {
            // Ваша логика обработки
            // Например, создать папку для проекта в MinIO
            await _fileService.CreateProjectFolderAsync(payload.ProjectId, ct);
        }
    });

builder.Services.RegisterEventHandler<ProjectDeletedEvent>(
    EventTypes.ProjectDeleted,
    async (envelope, ct) =>
    {
        var payload = JsonSerializer.Deserialize<ProjectDeletedEvent>(
            JsonSerializer.Serialize(envelope.Payload),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (payload != null)
        {
            // Удалить все файлы проекта
            await _fileService.DeleteProjectFilesAsync(payload.ProjectId, ct);
        }
    });
```

#### 2. Реализация IProcessedEventsRepository

```csharp
// Infrastructure/Repositories/ProcessedEventsRepository.cs
using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Messaging;

public class ProcessedEventsRepository : IProcessedEventsRepository
{
    private readonly FileServiceDbContext _dbContext;

    public ProcessedEventsRepository(FileServiceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> IsProcessedAsync(
        string eventId, 
        string consumerService, 
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.ProcessedEvents
            .AnyAsync(e => 
                e.EventId == eventId && 
                e.ConsumerService == consumerService, 
                cancellationToken);
    }

    public async Task MarkAsProcessedAsync(
        string eventId, 
        string consumerService, 
        CancellationToken cancellationToken = default)
    {
        var processedEvent = new ProcessedEvent
        {
            EventId = eventId,
            ConsumerService = consumerService,
            HandledAt = DateTime.UtcNow
        };

        _dbContext.ProcessedEvents.Add(processedEvent);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
```

#### 3. Entity для ProcessedEvent

```csharp
// Infrastructure/Entities/ProcessedEventEntity.cs
public class ProcessedEventEntity
{
    public string EventId { get; set; }
    public DateTime HandledAt { get; set; }
    public string ConsumerService { get; set; }
}
```

#### 4. DbContext

```csharp
public class FileServiceDbContext : DbContext
{
    public DbSet<ProcessedEventEntity> ProcessedEvents { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProcessedEventEntity>(entity =>
        {
            entity.HasKey(e => new { e.EventId, e.ConsumerService });
            entity.ToTable("processed_events");
        });
    }
}
```

---

### Пример 3: NotificationService (потребление ВСЕХ событий)

```csharp
// Program.cs
builder.Services.AddRabbitMQMessaging(builder.Configuration);
builder.Services.AddScoped<IProcessedEventsRepository, ProcessedEventsRepository>();

// Подписываемся на все события проектов
builder.Services.AddEventConsumer(
    queueName: "notif.project-events",
    serviceName: "NotificationService",
    exchange: Exchanges.ProjectEvents,
    routingKeyPattern: "*" // Все события
);

// Обработчик для любого события проекта
builder.Services.RegisterEventHandler<ProjectCreatedEvent>(
    EventTypes.ProjectCreated,
    async (envelope, ct) => await HandleProjectCreatedAsync(envelope, ct));

builder.Services.RegisterEventHandler<ProjectMemberAddedEvent>(
    EventTypes.ProjectMemberAdded,
    async (envelope, ct) => await HandleMemberAddedAsync(envelope, ct));

// ... другие обработчики
```

---

## Схема работы

### Публикация (ProjectService)
```
CreateProjectUseCase
    ↓
IEventPublisher.PublishAsync()
    ↓
RabbitMQEventPublisher
    ↓
RabbitMQ Exchange (project.events)
    ↓
Routing Key (project.created)
```

### Потребление (FileService)
```
RabbitMQ Queue (filesvc.project-events)
    ↓
RabbitMQEventConsumer (фоновый сервис)
    ↓
Проверка идемпотентности (IProcessedEventsRepository)
    ↓
IEventConsumerRegistry.GetHandler()
    ↓
Зарегистрированный обработчик
    ↓
Ваша бизнес-логика
```

---

## Важные моменты

1. **IProcessedEventsRepository** нужно реализовать в каждом сервисе, который потребляет события
2. **Таблица processed_events** создается один раз в БД каждого сервиса (SQL скрипт)
3. **EventFactory** используется автоматически, не требует настройки
4. **DLQ** создается автоматически для каждой очереди
5. **Идемпотентность** проверяется автоматически перед обработкой события

---

## Типичные сценарии

| Сервис | Роль | Классы |
|--------|------|--------|
| **ProjectService** | Publisher | `IEventPublisher` |
| **FileService** | Consumer | `IProcessedEventsRepository`, обработчики |
| **NotificationService** | Consumer | `IProcessedEventsRepository`, обработчики |
| **SubscriptionService** | Publisher + Consumer | `IEventPublisher`, `IProcessedEventsRepository` |

