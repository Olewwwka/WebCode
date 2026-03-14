# FileService - Полная спецификация

## 📋 Обзор

**FileService** - микросервис для управления файлами проектов. Отвечает за хранение файлов в MinIO (S3-совместимое хранилище), управление метаданными в PostgreSQL, генерацию presigned URLs для загрузки/скачивания, проверку прав доступа через ProjectService и публикацию событий в RabbitMQ.

**Порт**: `5075` (следующий после ProjectService `5074`)

**Архитектура**: Clean Architecture (Core, Application, Infrastructure, API)

---

## 🏗️ Структура проекта

```
FileService/
├── FileService.API/                    # Web API слой
│   ├── Controllers/                   # REST API контроллеры
│   │   └── FilesController.cs         # Основной контроллер для работы с файлами
│   ├── Extensions/                    # Extension методы для DI
│   │   ├── AuthorizationExtension.cs # JWT авторизация
│   │   ├── DbContextExtension.cs     # EF Core настройка
│   │   ├── MiddlewareExtension.cs    # Middleware регистрация
│   │   ├── MinIOExtension.cs          # MinIO клиент настройка
│   │   ├── ServicesExtension.cs     # Регистрация сервисов
│   │   └── CachingExtension.cs        # Redis кэширование
│   ├── Middlewares/                   # Middleware компоненты
│   │   ├── GlobalExceptionHandler.cs # Глобальная обработка исключений
│   │   ├── RequestLoggingMiddleware.cs # Логирование запросов
│   │   └── CorrelationIdMiddleware.cs # Correlation ID
│   ├── Program.cs                     # Точка входа
│   ├── appsettings.json               # Конфигурация
│   └── appsettings.Development.json  # Dev конфигурация
│
├── FileService.Application/            # Application слой (бизнес-логика)
│   ├── Contracts/                     # Контракты запросов/ответов
│   │   └── Requests/
│   │       ├── GenerateUploadUrlRequest.cs
│   │       ├── CompleteFileUploadRequest.cs
│   │       ├── RenameFileRequest.cs
│   │       └── MoveFileRequest.cs
│   ├── DTO/                           # Data Transfer Objects
│   │   ├── FileMetadataDto.cs        # Метаданные файла
│   │   ├── FileTreeDto.cs            # Дерево файлов
│   │   ├── PresignedUrlDto.cs        # Presigned URL ответ
│   │   └── PagedResultDto.cs         # Пагинация (из Shared)
│   ├── Mappers/                       # AutoMapper профили
│   │   └── FileProfile.cs
│   ├── Services/                     # Application сервисы
│   │   ├── IProjectPermissionService.cs # Интерфейс для проверки прав через ProjectService
│   │   ├── ProjectPermissionService.cs  # HTTP клиент для ProjectService
│   │   ├── IMinIOService.cs          # Интерфейс для работы с MinIO
│   │   └── MinIOService.cs           # Реализация MinIO операций
│   ├── UseCases/                     # CQRS Use Cases
│   │   ├── Commands/                 # Команды (изменения)
│   │   │   ├── GenerateUploadUrlCommand.cs
│   │   │   ├── CompleteFileUploadCommand.cs
│   │   │   ├── DeleteFileCommand.cs
│   │   │   ├── RenameFileCommand.cs
│   │   │   └── MoveFileCommand.cs
│   │   ├── CommandHandlers/          # Обработчики команд
│   │   │   ├── GenerateUploadUrlCommandHandler.cs
│   │   │   ├── CompleteFileUploadCommandHandler.cs
│   │   │   ├── DeleteFileCommandHandler.cs
│   │   │   ├── RenameFileCommandHandler.cs
│   │   │   └── MoveFileCommandHandler.cs
│   │   ├── Queries/                  # Запросы (чтение)
│   │   │   ├── GetFileMetadataQuery.cs
│   │   │   ├── GetFileDownloadUrlQuery.cs
│   │   │   ├── GetProjectFilesQuery.cs
│   │   │   └── GetFileTreeQuery.cs
│   │   └── QueryHandlers/            # Обработчики запросов
│   │       ├── GetFileMetadataQueryHandler.cs
│   │       ├── GetFileDownloadUrlQueryHandler.cs
│   │       ├── GetProjectFilesQueryHandler.cs
│   │       └── GetFileTreeQueryHandler.cs
│   └── Validators/                   # FluentValidation валидаторы
│       ├── GenerateUploadUrlCommandValidator.cs
│       ├── CompleteFileUploadCommandValidator.cs
│       ├── DeleteFileCommandValidator.cs
│       ├── RenameFileCommandValidator.cs
│       └── MoveFileCommandValidator.cs
│
├── FileService.Core/                  # Domain слой
│   ├── Abstractions/                 # Интерфейсы
│   │   ├── IFileMetadataRepository.cs
│   │   ├── IRepository.cs            # Базовый интерфейс репозитория
│   │   └── PagingOptions.cs          # Опции пагинации
│   ├── Entities/                      # Domain сущности
│   │   └── FileMetadata.cs           # Метаданные файла
│   ├── Enums/                        # Перечисления
│   │   └── FileType.cs               # Типы файлов (Code, Document, Image, etc.)
│   ├── Exceptions/                   # Domain исключения
│   │   ├── FileNotFoundException.cs
│   │   ├── FileAccessDeniedException.cs
│   │   ├── InvalidFileOperationException.cs
│   │   └── FileUploadFailedException.cs
│   └── Constants/                    # Константы
│       └── ValidationConstants.cs   # Ограничения валидации
│
└── FileService.Infrastructure/        # Infrastructure слой
    ├── Configurations/                # EF Core конфигурации
    │   └── FileMetadataConfiguration.cs
    ├── Repositories/                  # Реализации репозиториев
    │   ├── FileMetadataRepository.cs
    │   └── RepositoryBase.cs          # Базовый репозиторий
    ├── Services/                      # Infrastructure сервисы
    │   └── MinIOService.cs            # Реализация MinIO клиента
    ├── FileServiceDbContext.cs        # EF Core DbContext
    └── Migrations/                    # Миграции БД

```

---

## 🗄️ База данных

### Таблица: `file_metadata`

**Назначение**: Хранение метаданных файлов проектов

**Структура**:
```sql
CREATE TABLE file_metadata (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    project_id UUID NOT NULL,
    file_name VARCHAR(500) NOT NULL,
    file_path VARCHAR(1000) NOT NULL,  -- Путь в MinIO bucket (например: projects/{projectId}/files/{fileName})
    minio_object_name VARCHAR(1000) NOT NULL,  -- Полное имя объекта в MinIO
    file_type VARCHAR(100),             -- MIME type
    file_size BIGINT NOT NULL,          -- Размер в байтах
    uploaded_by UUID NOT NULL,          -- ID пользователя, загрузившего файл
    uploaded_at TIMESTAMPTZ NOT NULL,
    last_modified_at TIMESTAMPTZ NOT NULL,
    is_deleted BOOLEAN DEFAULT FALSE,
    deleted_at TIMESTAMPTZ,
    parent_directory_id UUID,           -- Для поддержки иерархии (опционально)
    
    CONSTRAINT fk_file_metadata_project 
        FOREIGN KEY (project_id) REFERENCES projectservice_db.projects(id) ON DELETE CASCADE,
    CONSTRAINT fk_file_metadata_uploader 
        FOREIGN KEY (uploaded_by) REFERENCES identityservice_db.users(id),
    CONSTRAINT fk_file_metadata_parent 
        FOREIGN KEY (parent_directory_id) REFERENCES file_metadata(id) ON DELETE SET NULL
);

-- Индексы
CREATE INDEX ix_file_metadata_project_id ON file_metadata(project_id);
CREATE INDEX ix_file_metadata_project_id_is_deleted ON file_metadata(project_id, is_deleted);
CREATE INDEX ix_file_metadata_minio_object_name ON file_metadata(minio_object_name);
CREATE INDEX ix_file_metadata_parent_directory_id ON file_metadata(parent_directory_id);
```

**Особенности**:
- Soft delete через `is_deleted` и `deleted_at`
- Поддержка иерархии файлов через `parent_directory_id`
- Связь с проектом через `project_id` (внешний ключ на ProjectService)
- Связь с пользователем через `uploaded_by` (внешний ключ на IdentityService)

---

## 📦 Entity: FileMetadata

```csharp
namespace FileService.Core.Entities;

public class FileMetadata
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    
    public string FileName { get; set; }              // Имя файла (например: "main.cs")
    public string FilePath { get; set; }              // Логический путь (например: "src/main.cs")
    public string MinIOObjectName { get; set; }       // Полное имя в MinIO (например: "projects/{projectId}/files/src/main.cs")
    
    public string? FileType { get; set; }             // MIME type (например: "text/plain", "application/json")
    public long FileSize { get; set; }                // Размер в байтах
    
    public Guid UploadedBy { get; set; }               // ID пользователя
    public DateTime UploadedAt { get; set; }
    public DateTime LastModifiedAt { get; set; }
    
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    
    public Guid? ParentDirectoryId { get; set; }      // Для иерархии (null для корня)
    public FileMetadata? ParentDirectory { get; set; } // Навигационное свойство
    public List<FileMetadata>? Children { get; set; } // Дочерние файлы/папки
}
```

---

## 🔐 Права доступа

### Интеграция с ProjectService

FileService **НЕ** хранит информацию о правах доступа. Вместо этого он делает HTTP запросы к ProjectService для проверки прав.

**Сервис**: `IProjectPermissionService`

**Методы**:
```csharp
public interface IProjectPermissionService
{
    // Проверка прав на просмотр файлов проекта
    Task<bool> CanViewFilesAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
    
    // Проверка прав на редактирование файлов (загрузка, удаление, переименование)
    Task<bool> CanEditFilesAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
    
    // Проверка прав на управление проектом (для особых операций)
    Task<bool> CanManageProjectAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
}
```

**Реализация через HTTP клиент**:
- Endpoint: `GET /api/v1/projects/{projectId}/members/{userId}/permissions`
- Или: `GET /api/v1/projects/{projectId}/permissions?userId={userId}`
- Ответ: `{ "canViewFiles": true, "canEditFiles": true, "canManageProject": false }`

**Альтернативный подход** (если ProjectService не предоставляет такой endpoint):
- Использовать существующий `IPermissionService` из ProjectService через gRPC или shared library
- Или делать запрос к `GET /api/v1/projects/{projectId}/members` и проверять роль пользователя локально

**Права по ролям** (из ProjectService):
- **Owner**: Все права (просмотр, редактирование, удаление)
- **Admin**: Все права (просмотр, редактирование, удаление)
- **Contributor**: Просмотр и редактирование (загрузка, переименование, но не удаление)
- **Reader**: Только просмотр (скачивание)

---

## 🪣 MinIO (S3) структура

### Bucket: `project-files`

**Структура объектов**:
```
project-files/
├── projects/
│   ├── {projectId}/
│   │   ├── files/
│   │   │   ├── src/
│   │   │   │   ├── main.cs
│   │   │   │   └── utils.cs
│   │   │   ├── README.md
│   │   │   └── .gitignore
│   │   └── snapshots/          # Для CollaborationService (опционально)
│   │       └── {timestamp}/
```

**Именование объектов**:
- Полный путь: `projects/{projectId}/files/{filePath}`
- Пример: `projects/123e4567-e89b-12d3-a456-426614174000/files/src/main.cs`

**Настройки bucket**:
- Versioning: включено (для восстановления удаленных файлов)
- Lifecycle policies: удаление файлов через 30 дней после soft delete
- CORS: настроен для прямых загрузок с фронтенда

---

## 📡 API Endpoints

### Базовый URL
```
http://localhost:5075/api/v1
```

### Аутентификация
Все эндпоинты требуют JWT токен:
```
Authorization: Bearer {token}
```

---

### 1. Генерация Presigned URL для загрузки

**POST** `/api/v1/projects/{projectId}/files/upload-url`

**Request Body**:
```json
{
  "fileName": "main.cs",
  "filePath": "src/main.cs",           // Логический путь в проекте
  "fileSize": 1024,                    // Размер в байтах (для валидации)
  "fileType": "text/plain",            // MIME type (опционально)
  "contentType": "text/plain"          // Для presigned URL
}
```

**Response**: `200 OK`
```json
{
  "uploadUrl": "https://minio.example.com/project-files/projects/.../files/src/main.cs?X-Amz-Algorithm=...",
  "fileId": "guid",                    // Временный ID, будет заменен после CompleteFileUpload
  "expiresAt": "2025-01-01T12:00:00Z" // Время истечения URL (15 минут)
}
```

**Логика**:
1. Проверка прав: `CanEditFilesAsync(projectId, userId)`
2. Валидация имени файла и пути
3. Проверка размера файла (максимум 100MB по умолчанию)
4. Генерация временного `fileId`
5. Создание presigned PUT URL в MinIO (действителен 15 минут)
6. Возврат URL клиенту

**Ошибки**:
- `403 Forbidden` - нет прав на редактирование
- `400 Bad Request` - невалидные параметры (имя файла, размер)
- `409 Conflict` - файл с таким путем уже существует

---

### 2. Завершение загрузки файла

**POST** `/api/v1/projects/{projectId}/files/{fileId}/complete`

**Request Body**:
```json
{
  "minioObjectName": "projects/{projectId}/files/src/main.cs",  // Полное имя объекта в MinIO
  "fileSize": 1024,                    // Фактический размер загруженного файла
  "fileType": "text/plain"             // MIME type (если не был указан при генерации URL)
}
```

**Response**: `200 OK`
```json
{
  "id": "guid",
  "projectId": "guid",
  "fileName": "main.cs",
  "filePath": "src/main.cs",
  "fileType": "text/plain",
  "fileSize": 1024,
  "uploadedBy": "guid",
  "uploadedAt": "2025-01-01T12:00:00Z",
  "lastModifiedAt": "2025-01-01T12:00:00Z"
}
```

**Логика**:
1. Проверка прав: `CanEditFilesAsync(projectId, userId)`
2. Проверка существования объекта в MinIO
3. Валидация размера файла (должен совпадать с указанным при генерации URL)
4. Создание записи `FileMetadata` в БД
5. Публикация события `ProjectFileAddedEvent` в RabbitMQ
6. Возврат метаданных файла

**Ошибки**:
- `403 Forbidden` - нет прав
- `404 Not Found` - файл не найден в MinIO
- `400 Bad Request` - размер файла не совпадает
- `409 Conflict` - файл с таким путем уже существует

---

### 3. Получение Presigned URL для скачивания

**GET** `/api/v1/projects/{projectId}/files/{fileId}/download-url`

**Query Parameters**:
- `expiresIn` (int, optional) - время жизни URL в секундах (по умолчанию 60 секунд, максимум 3600)

**Response**: `200 OK`
```json
{
  "downloadUrl": "https://minio.example.com/project-files/projects/.../files/src/main.cs?X-Amz-Algorithm=...",
  "expiresAt": "2025-01-01T12:01:00Z"
}
```

**Логика**:
1. Проверка прав: `CanViewFilesAsync(projectId, userId)`
2. Получение `FileMetadata` из БД
3. Проверка, что файл не удален (`IsDeleted == false`)
4. Проверка существования объекта в MinIO
5. Генерация presigned GET URL
6. Возврат URL

**Ошибки**:
- `403 Forbidden` - нет прав на просмотр
- `404 Not Found` - файл не найден

---

### 4. Получение метаданных файла

**GET** `/api/v1/projects/{projectId}/files/{fileId}`

**Response**: `200 OK`
```json
{
  "id": "guid",
  "projectId": "guid",
  "fileName": "main.cs",
  "filePath": "src/main.cs",
  "fileType": "text/plain",
  "fileSize": 1024,
  "uploadedBy": "guid",
  "uploadedAt": "2025-01-01T12:00:00Z",
  "lastModifiedAt": "2025-01-01T12:00:00Z",
  "parentDirectoryId": "guid" | null
}
```

**Логика**:
1. Проверка прав: `CanViewFilesAsync(projectId, userId)`
2. Получение `FileMetadata` из БД
3. Возврат DTO

---

### 5. Получение списка файлов проекта

**GET** `/api/v1/projects/{projectId}/files`

**Query Parameters**:
- `path` (string, optional) - фильтр по пути (например: "src/")
- `includeDeleted` (bool, default: false) - включать удаленные файлы
- `page` (int, default: 1) - номер страницы
- `size` (int, default: 50) - размер страницы

**Response**: `200 OK`
```json
{
  "items": [
    {
      "id": "guid",
      "fileName": "main.cs",
      "filePath": "src/main.cs",
      "fileType": "text/plain",
      "fileSize": 1024,
      "uploadedBy": "guid",
      "uploadedAt": "2025-01-01T12:00:00Z",
      "lastModifiedAt": "2025-01-01T12:00:00Z"
    }
  ],
  "totalCount": 100,
  "page": 1,
  "pageSize": 50,
  "totalPages": 2,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

**Логика**:
1. Проверка прав: `CanViewFilesAsync(projectId, userId)`
2. Запрос к репозиторию с фильтрами
3. Возврат пагинированного списка

---

### 6. Получение дерева файлов проекта

**GET** `/api/v1/projects/{projectId}/files/tree`

**Query Parameters**:
- `rootPath` (string, optional) - корневой путь для дерева (по умолчанию: корень проекта)

**Response**: `200 OK`
```json
{
  "id": "guid",
  "fileName": "root",
  "filePath": "",
  "fileType": "directory",
  "fileSize": 0,
  "children": [
    {
      "id": "guid",
      "fileName": "src",
      "filePath": "src",
      "fileType": "directory",
      "fileSize": 0,
      "children": [
        {
          "id": "guid",
          "fileName": "main.cs",
          "filePath": "src/main.cs",
          "fileType": "text/plain",
          "fileSize": 1024,
          "children": null
        }
      ]
    },
    {
      "id": "guid",
      "fileName": "README.md",
      "filePath": "README.md",
      "fileType": "text/markdown",
      "fileSize": 512,
      "children": null
    }
  ]
}
```

**Логика**:
1. Проверка прав: `CanViewFilesAsync(projectId, userId)`
2. Получение всех файлов проекта (или из указанного пути)
3. Построение иерархического дерева на основе `filePath`
4. Возврат дерева

**Особенности**:
- Виртуальные "директории" создаются на основе путей файлов
- Если файл имеет `parentDirectoryId`, используется он, иначе парсится `filePath`

---

### 7. Удаление файла

**DELETE** `/api/v1/projects/{projectId}/files/{fileId}`

**Query Parameters**:
- `permanent` (bool, default: false) - полное удаление (удаляет из MinIO и БД)

**Response**: `204 No Content`

**Логика** (soft delete, `permanent=false`):
1. Проверка прав: `CanEditFilesAsync(projectId, userId)`
2. Получение `FileMetadata` из БД
3. Установка `IsDeleted = true`, `DeletedAt = DateTime.UtcNow`
4. Публикация события `ProjectFileDeletedEvent` в RabbitMQ
5. Возврат `204 No Content`

**Логика** (hard delete, `permanent=true`):
1. Проверка прав: `CanManageProjectAsync(projectId, userId)` (только Owner/Admin)
2. Получение `FileMetadata` из БД
3. Удаление объекта из MinIO
4. Удаление записи из БД
5. Публикация события `ProjectFileDeletedEvent` в RabbitMQ
6. Возврат `204 No Content`

**Ошибки**:
- `403 Forbidden` - нет прав
- `404 Not Found` - файл не найден

---

### 8. Переименование файла

**PATCH** `/api/v1/projects/{projectId}/files/{fileId}/rename`

**Request Body**:
```json
{
  "newFileName": "main_updated.cs"
}
```

**Response**: `200 OK`
```json
{
  "id": "guid",
  "fileName": "main_updated.cs",
  "filePath": "src/main_updated.cs",  // Путь обновлен автоматически
  ...
}
```

**Логика**:
1. Проверка прав: `CanEditFilesAsync(projectId, userId)`
2. Получение `FileMetadata` из БД
3. Валидация нового имени файла
4. Проверка, что файл с новым путем не существует
5. Обновление `FileName` и `FilePath` в БД
6. Обновление `LastModifiedAt`
7. Возврат обновленных метаданных

**Ошибки**:
- `403 Forbidden` - нет прав
- `404 Not Found` - файл не найден
- `409 Conflict` - файл с новым именем уже существует

---

### 9. Перемещение файла

**PATCH** `/api/v1/projects/{projectId}/files/{fileId}/move`

**Request Body**:
```json
{
  "newPath": "src/utils/main.cs"  // Новый путь (директория + имя файла)
}
```

**Response**: `200 OK`
```json
{
  "id": "guid",
  "fileName": "main.cs",
  "filePath": "src/utils/main.cs",  // Обновленный путь
  ...
}
```

**Логика**:
1. Проверка прав: `CanEditFilesAsync(projectId, userId)`
2. Получение `FileMetadata` из БД
3. Валидация нового пути
4. Проверка, что файл с новым путем не существует
5. **Перемещение объекта в MinIO** (копирование + удаление старого)
6. Обновление `FilePath` и `MinIOObjectName` в БД
7. Обновление `LastModifiedAt`
8. Возврат обновленных метаданных

**Особенности**:
- MinIO не поддерживает "перемещение" напрямую, поэтому используется копирование + удаление
- Операция атомарная: если копирование успешно, удаляется старый объект

**Ошибки**:
- `403 Forbidden` - нет прав
- `404 Not Found` - файл не найден
- `409 Conflict` - файл с новым путем уже существует
- `500 Internal Server Error` - ошибка при перемещении в MinIO

---

## 🔔 События RabbitMQ

### Exchange: `file.events` (Topic)

### 1. ProjectFileAddedEvent

**Routing Key**: `project.file.added`

**Публикуется при**: Успешном завершении загрузки файла (`CompleteFileUpload`)

**Структура** (уже определена в `Shared.Contracts.Events.FileEvents.cs`):
```csharp
public class ProjectFileAddedEvent : IEvent
{
    public string EventType => EventTypes.ProjectFileAdded;
    public int SchemaVersion => 1;
    
    public required Guid FileId { get; init; }
    public required Guid ProjectId { get; init; }
    public required string Filename { get; init; }
    public required string Path { get; init; }
    public required long Size { get; init; }
    public required Guid UploaderId { get; init; }
    public required DateTime CreatedAt { get; init; }
}
```

**Потребители**:
- ProjectService - обновление истории проекта
- CollaborationService - инвалидация кэша редактора
- NotificationService (будущий) - уведомление участникам проекта

---

### 2. ProjectFileDeletedEvent

**Routing Key**: `project.file.deleted`

**Публикуется при**: Удалении файла (soft или hard delete)

**Структура**:
```csharp
public class ProjectFileDeletedEvent : IEvent
{
    public string EventType => EventTypes.ProjectFileDeleted;
    public int SchemaVersion => 1;
    
    public required Guid FileId { get; init; }
    public required Guid ProjectId { get; init; }
    public required string Filename { get; init; }
    public required string Path { get; init; }
    public required Guid DeletedBy { get; init; }
    public required DateTime DeletedAt { get; init; }
    public required bool IsPermanent { get; init; }  // true для hard delete
}
```

**Потребители**:
- ProjectService - обновление истории проекта
- CollaborationService - инвалидация кэша редактора

---

### 3. ProjectFileRenamedEvent (опционально)

**Routing Key**: `project.file.renamed`

**Публикуется при**: Переименовании файла

**Структура**:
```csharp
public class ProjectFileRenamedEvent : IEvent
{
    public string EventType => EventTypes.ProjectFileRenamed;
    public int SchemaVersion => 1;
    
    public required Guid FileId { get; init; }
    public required Guid ProjectId { get; init; }
    public required string OldFilename { get; init; }
    public required string NewFilename { get; init; }
    public required string OldPath { get; init; }
    public required string NewPath { get; init; }
    public required Guid RenamedBy { get; init; }
    public required DateTime RenamedAt { get; init; }
}
```

---

### 4. ProjectFileMovedEvent (опционально)

**Routing Key**: `project.file.moved`

**Публикуется при**: Перемещении файла

**Структура**:
```csharp
public class ProjectFileMovedEvent : IEvent
{
    public string EventType => EventTypes.ProjectFileMoved;
    public int SchemaVersion => 1;
    
    public required Guid FileId { get; init; }
    public required Guid ProjectId { get; init; }
    public required string Filename { get; init; }
    public required string OldPath { get; init; }
    public required string NewPath { get; init; }
    public required Guid MovedBy { get; init; }
    public required DateTime MovedAt { get; init; }
}
```

---

## ⚙️ Конфигурация

### appsettings.json

```json
{
  "ConnectionStrings": {
    "FileServiceDb": "Host=localhost;Port=5432;Database=fileservice_db;Username=postgres;Password=postgres"
  },
  "MinIO": {
    "Endpoint": "localhost:9000",
    "AccessKey": "minioadmin",
    "SecretKey": "minioadmin",
    "UseSSL": false,
    "BucketName": "project-files",
    "Region": "us-east-1"
  },
  "ProjectService": {
    "BaseUrl": "http://localhost:5074/api/v1",
    "Timeout": 30
  },
  "RabbitMQ": {
    "HostName": "localhost",
    "Port": 5672,
    "UserName": "guest",
    "Password": "guest",
    "VirtualHost": "/",
    "ConnectionTimeout": 30,
    "RequestedHeartbeat": 60
  },
  "Redis": {
    "ConnectionString": "localhost:6379",
    "InstanceName": "FileService"
  },
  "Jwt": {
    "Issuer": "identity_issuer",
    "Audience": "identity_audience",
    "SecretKey": "SecretKey123...",
    "RequireHttpsMetadata": false,
    "ValidateIssuer": true,
    "ValidateAudience": true,
    "ValidateLifetime": true
  },
  "FileService": {
    "MaxFileSize": 104857600,  // 100 MB в байтах
    "PresignedUrlExpirationMinutes": 15,  // Для загрузки
    "DownloadUrlExpirationSeconds": 60,   // Для скачивания
    "AllowedFileTypes": [                 // Опционально: белый список MIME типов
      "text/plain",
      "text/markdown",
      "application/json",
      "application/xml"
    ]
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  },
  "AllowedHosts": "*"
}
```

---

## 🔧 Зависимости

### NuGet пакеты

**FileService.API**:
- `Microsoft.AspNetCore.OpenApi` (9.0)
- `Swashbuckle.AspNetCore` (6.x)
- `Microsoft.AspNetCore.Authentication.JwtBearer` (9.0)
- `MediatR` (12.x)
- `FluentValidation.AspNetCore` (11.x)
- `AutoMapper` (15.x)
- `Shared.Infrastructure` (локальный проект)
- `Shared.Contracts` (локальный проект)

**FileService.Application**:
- `MediatR` (12.x)
- `FluentValidation` (11.x)
- `AutoMapper` (15.x)
- `Shared.Contracts` (локальный проект)
- `FileService.Core` (локальный проект)

**FileService.Infrastructure**:
- `Microsoft.EntityFrameworkCore` (9.0)
- `Npgsql.EntityFrameworkCore.PostgreSQL` (9.0)
- `Minio` (5.x) - клиент для MinIO
- `FileService.Core` (локальный проект)

**FileService.Core**:
- Только базовые типы .NET, без внешних зависимостей

---

## 🚀 Процесс загрузки файла (клиент-сервер)

### Шаг 1: Генерация Presigned URL

1. **Клиент** → `POST /api/v1/projects/{projectId}/files/upload-url`
   - Отправляет метаданные файла (имя, путь, размер, тип)
   - JWT токен в заголовке

2. **FileService**:
   - Проверяет JWT токен
   - Извлекает `userId` из токена
   - Проверяет права через `ProjectPermissionService.CanEditFilesAsync(projectId, userId)`
   - Валидирует параметры (имя файла, размер)
   - Генерирует временный `fileId`
   - Создает presigned PUT URL в MinIO (действителен 15 минут)
   - Возвращает URL и `fileId`

3. **Клиент** получает:
   ```json
   {
     "uploadUrl": "https://minio...",
     "fileId": "temp-guid",
     "expiresAt": "..."
   }
   ```

### Шаг 2: Прямая загрузка в MinIO

4. **Клиент** → `PUT {uploadUrl}` (прямо в MinIO)
   - Загружает файл напрямую в MinIO, минуя FileService
   - Использует presigned URL
   - Указывает `Content-Type` заголовок

5. **MinIO** сохраняет файл в bucket `project-files`

### Шаг 3: Завершение загрузки

6. **Клиент** → `POST /api/v1/projects/{projectId}/files/{fileId}/complete`
   - Отправляет `minioObjectName` и фактический размер файла
   - JWT токен в заголовке

7. **FileService**:
   - Проверяет права
   - Проверяет существование объекта в MinIO
   - Валидирует размер файла
   - Создает запись `FileMetadata` в БД
   - Публикует событие `ProjectFileAddedEvent` в RabbitMQ
   - Возвращает метаданные файла

---

## 🔍 Процесс скачивания файла

1. **Клиент** → `GET /api/v1/projects/{projectId}/files/{fileId}/download-url`
   - JWT токен в заголовке

2. **FileService**:
   - Проверяет права через `ProjectPermissionService.CanViewFilesAsync(projectId, userId)`
   - Получает `FileMetadata` из БД
   - Проверяет существование объекта в MinIO
   - Генерирует presigned GET URL (действителен 60 секунд)
   - Возвращает URL

3. **Клиент** → `GET {downloadUrl}` (прямо в MinIO)
   - Скачивает файл напрямую из MinIO

---

## 🗂️ Иерархия файлов

### Подход 1: Виртуальные директории (рекомендуется)

Файлы хранятся с полным путем в `filePath` (например: `src/main.cs`), но в БД нет отдельных записей для директорий. Дерево строится на основе парсинга путей.

**Преимущества**:
- Проще реализация
- Меньше записей в БД
- Быстрее операции

**Недостатки**:
- Нет метаданных для директорий (дата создания, владелец)
- Сложнее управление правами на уровне директорий

### Подход 2: Реальные директории в БД

Создаются отдельные записи `FileMetadata` с `fileType = "directory"` для каждой директории.

**Преимущества**:
- Полный контроль над директориями
- Метаданные для директорий
- Права доступа на уровне директорий

**Недостатки**:
- Больше записей в БД
- Сложнее синхронизация (нужно создавать директории при создании файлов)

**Рекомендация**: Начать с Подхода 1, при необходимости перейти к Подходу 2.

---

## 🛡️ Безопасность

### 1. Валидация файлов

- **Размер**: Максимум 100MB (настраивается в конфигурации)
- **Имя файла**: Запрещены символы `<>:"/\|?*` и управляющие символы
- **Путь**: Запрещены относительные пути (`../`, `./`)
- **Тип файла**: Опциональный белый список MIME типов

### 2. Presigned URLs

- **Время жизни**: 15 минут для загрузки, 60 секунд для скачивания
- **Подпись**: Используется секретный ключ MinIO
- **Ограничения**: Можно указать `Content-Type` и размер файла

### 3. Проверка прав доступа

- Все операции проверяют права через `ProjectPermissionService`
- Кэширование результатов проверки прав (Redis, 5 минут)

### 4. Защита от переполнения

- Ограничение размера файла на уровне MinIO bucket policy
- Rate limiting на уровне API (опционально)

---

## 📊 Производительность

### Кэширование

- **Метаданные файлов**: Redis, TTL 5 минут
- **Результаты проверки прав**: Redis, TTL 5 минут
- **Дерево файлов**: Redis, TTL 1 минута

### Оптимизации

- **Пагинация**: Все списки файлов пагинированы
- **Индексы БД**: На `project_id`, `is_deleted`, `minio_object_name`
- **Асинхронные операции**: Все I/O операции асинхронные

---

## 🧪 Тестирование

### Unit тесты

- Use Cases (Command/Query Handlers)
- Валидаторы
- Сервисы (MinIOService, ProjectPermissionService)

### Integration тесты

- API endpoints
- Интеграция с MinIO
- Интеграция с ProjectService (mock HTTP клиент)

### E2E тесты

- Полный цикл загрузки файла
- Полный цикл скачивания файла
- Переименование и перемещение

---

## 📝 Логирование

### Уровни логирования

- **Information**: Успешные операции (загрузка, удаление)
- **Warning**: Предупреждения (файл не найден в MinIO, но есть в БД)
- **Error**: Ошибки (ошибка MinIO, ошибка БД, ошибка проверки прав)

### Структурированное логирование

```csharp
_logger.LogInformation(
    "File uploaded: {FileId}, Project: {ProjectId}, User: {UserId}, Size: {FileSize}",
    fileId, projectId, userId, fileSize);
```

---

## 🔄 Миграции БД

### Первая миграция: `20250108_init_file_metadata`

Создает таблицу `file_metadata` со всеми индексами и внешними ключами.

---

## 🚨 Обработка ошибок

### Глобальный обработчик исключений

- `FileNotFoundException` → `404 Not Found`
- `FileAccessDeniedException` → `403 Forbidden`
- `InvalidFileOperationException` → `400 Bad Request`
- `FileUploadFailedException` → `500 Internal Server Error`

### Retry политики

- MinIO операции: 3 попытки с экспоненциальной задержкой
- HTTP запросы к ProjectService: 3 попытки

---

## 📚 Дополнительные возможности (будущее)

1. **Версионирование файлов**: Хранение истории изменений файлов
2. **Сжатие**: Автоматическое сжатие больших файлов
3. **CDN интеграция**: Использование CDN для раздачи файлов
4. **Вирусосканирование**: Проверка загружаемых файлов
5. **Автоматическая очистка**: Удаление старых удаленных файлов (lifecycle policy)
6. **Метаданные EXIF**: Извлечение метаданных из изображений
7. **Предпросмотр**: Генерация превью для изображений и документов

---

## ✅ Чеклист реализации

### Этап 1: Базовая структура
- [ ] Создать структуру проекта (Core, Application, Infrastructure, API)
- [ ] Настроить DbContext и миграции
- [ ] Создать Entity `FileMetadata`
- [ ] Настроить MinIO клиент
- [ ] Реализовать базовые репозитории

### Этап 2: Use Cases
- [ ] `GenerateUploadUrlCommand` + Handler
- [ ] `CompleteFileUploadCommand` + Handler
- [ ] `GetFileDownloadUrlQuery` + Handler
- [ ] `DeleteFileCommand` + Handler
- [ ] `GetProjectFilesQuery` + Handler
- [ ] `GetFileTreeQuery` + Handler

### Этап 3: API
- [ ] `FilesController` с всеми endpoints
- [ ] Настроить JWT авторизацию
- [ ] Настроить Swagger
- [ ] Настроить CORS

### Этап 4: Интеграции
- [ ] Реализовать `ProjectPermissionService` (HTTP клиент)
- [ ] Настроить RabbitMQ и публикацию событий
- [ ] Настроить Redis для кэширования

### Этап 5: Дополнительные функции
- [ ] `RenameFileCommand` + Handler
- [ ] `MoveFileCommand` + Handler
- [ ] Валидаторы для всех команд
- [ ] Глобальная обработка исключений

### Этап 6: Тестирование и документация
- [ ] Unit тесты
- [ ] Integration тесты
- [ ] API документация (Swagger)
- [ ] README с инструкциями по запуску

---

**Конец спецификации**

















