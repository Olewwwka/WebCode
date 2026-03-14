# План разработки ProjectService

## Текущее состояние
✅ Структура проекта создана (Core, Application, Infrastructure, API)
✅ Entities созданы (Project, ProjectMember, ProjectHistory, ProjectInvite, ProjectFile)
✅ Enums созданы (ProjectLanguage, ProjectMemberPermissions, ProjectActions, ProjectInviteStatus)
✅ DbContext создан (базовая структура)
❌ Нет Application слоя (UseCases, DTOs, Validators)
❌ Нет Infrastructure (Repositories, EF Configurations, Migrations)
❌ Нет API контроллеров
❌ Нет SignalR Hub
❌ Нет интеграции с RabbitMQ
❌ Нет авторизации и проверки прав

---

## Этап 1: Подготовка Core слоя и обновление Entities

### 1.1 Обновление Entity Project
- [ ] Добавить поле `Description` (string?)
- [ ] Добавить поле `IsDeleted` (bool, default false)
- [ ] Добавить поле `DeletedAt` (DateTime?)
- [ ] Убедиться, что все навигационные свойства настроены

### 1.2 Обновление Entity ProjectMember
- [ ] Переименовать `MemberId` в `UserId` (для соответствия спецификации)
- [ ] Добавить поле `Role` (string или enum) - нужно решить формат
- [ ] Убедиться, что связь с Project настроена

### 1.3 Обновление Entity ProjectHistory
- [ ] Переименовать `UserId` в `ActorId` (для соответствия спецификации)
- [ ] Изменить `Details` на `JsonDocument` или `string` (JSONB в PostgreSQL)
- [ ] Убедиться, что связь с Project настроена

### 1.4 Обновление Entity ProjectInvite
- [ ] Добавить поле `InviteeEmail` (string)
- [ ] Добавить поле `Token` (string)
- [ ] Добавить поле `ExpiresAt` (DateTime)
- [ ] Убедиться, что связь с Project настроена

### 1.5 Создание Value Objects (опционально)
- [ ] ProjectId (обертка над Guid)
- [ ] UserId (обертка над Guid)

### 1.6 Создание Domain Exceptions
- [ ] `ProjectNotFoundException`
- [ ] `ProjectAccessDeniedException`
- [ ] `ProjectMemberNotFoundException`
- [ ] `InvalidProjectOperationException`
- [ ] `ProjectInviteExpiredException`

---

## Этап 2: Infrastructure - EF Core конфигурации и миграции

### 2.1 Создание EF Core Configurations
- [ ] `ProjectConfiguration`:
  - Настройка индексов (owner_id, is_deleted + created_at)
  - GIN индекс на name (trigram для поиска)
  - Настройка типов данных (timestamptz)
  - Настройка связей с другими сущностями
- [ ] `ProjectMemberConfiguration`:
  - Уникальный индекс (project_id, user_id)
  - Настройка связей
- [ ] `ProjectHistoryConfiguration`:
  - Индекс на project_id + created_at
  - Настройка JSONB для details
- [ ] `ProjectInviteConfiguration`:
  - Индекс на token
  - Индекс на project_id + invitee_email
  - Настройка связей

### 2.2 Обновление DbContext
- [ ] Настроить подключение к PostgreSQL
- [ ] Настроить Npgsql для JSONB
- [ ] Добавить поддержку soft delete (глобальный фильтр или в запросах)
- [ ] Настроить naming convention (snake_case для PostgreSQL)

### 2.3 Создание миграций
- [ ] Первая миграция: `20250107_init_projects`
- [ ] Проверить, что все индексы созданы
- [ ] Проверить, что все связи настроены

### 2.4 Настройка appsettings.json
- [ ] Добавить ConnectionString для PostgreSQL
- [ ] Добавить настройки RabbitMQ
- [ ] Добавить настройки Redis (для SignalR backplane)
- [ ] Добавить настройки JWT (для авторизации)

---

## Этап 3: Infrastructure - Repositories

### 3.1 Интерфейсы репозиториев (в Application слое)
- [ ] `IProjectRepository`:
  - `CreateAsync(Project)`
  - `GetByIdAsync(Guid, bool includeDeleted = false)`
  - `GetByOwnerIdAsync(Guid, PagingOptions)`
  - `GetByMemberIdAsync(Guid, PagingOptions)`
  - `SearchAsync(string searchTerm, PagingOptions)`
  - `UpdateAsync(Project)`
  - `SoftDeleteAsync(Guid)`
  - `RestoreAsync(Guid)`
- [ ] `IProjectMemberRepository`:
  - `AddAsync(ProjectMember)`
  - `GetByProjectIdAsync(Guid)`
  - `GetByProjectAndUserIdAsync(Guid projectId, Guid userId)`
  - `UpdateAsync(ProjectMember)`
  - `RemoveAsync(Guid)`
  - `IsMemberAsync(Guid projectId, Guid userId)`
- [ ] `IProjectHistoryRepository`:
  - `AddAsync(ProjectHistory)`
  - `GetByProjectIdAsync(Guid, int limit)`
- [ ] `IProjectInviteRepository`:
  - `CreateAsync(ProjectInvite)`
  - `GetByTokenAsync(string token)`
  - `GetByProjectIdAsync(Guid)`
  - `UpdateAsync(ProjectInvite)`

### 3.2 Реализация репозиториев (в Infrastructure слое)
- [ ] `ProjectRepository` (EF Core)
- [ ] `ProjectMemberRepository` (EF Core)
- [ ] `ProjectHistoryRepository` (EF Core)
- [ ] `ProjectInviteRepository` (EF Core)

### 3.3 Реализация IProcessedEventsRepository
- [ ] Создать Entity `ProcessedEvent`
- [ ] Создать таблицу через миграцию
- [ ] Реализовать `ProcessedEventsRepository`

---

## Этап 4: Application - DTOs и Validators

### 4.1 DTOs для Commands
- [ ] `CreateProjectCommand`:
  - Name (required, max 200)
  - Description (optional, max 1000)
  - Language (required, enum)
  - IsPublic (bool, default false)
  - OwnerId (из JWT токена)
- [ ] `UpdateProjectCommand`:
  - ProjectId (required)
  - Name (optional)
  - Description (optional)
  - Language (optional)
  - IsPublic (optional)
- [ ] `DeleteProjectCommand`:
  - ProjectId (required)
  - UserId (из JWT)
- [ ] `AddProjectMemberCommand`:
  - ProjectId (required)
  - UserId (required)
  - Role (required, string)
  - AddedBy (из JWT)
- [ ] `RemoveProjectMemberCommand`:
  - ProjectId (required)
  - UserId (required)
  - RemovedBy (из JWT)
- [ ] `UpdateMemberRoleCommand`:
  - ProjectId (required)
  - UserId (required)
  - NewRole (required)
  - UpdatedBy (из JWT)
- [ ] `InviteMemberCommand`:
  - ProjectId (required)
  - InviteeEmail (required, email validation)
  - InviterId (из JWT)
- [ ] `AcceptInviteCommand`:
  - Token (required)
  - UserId (из JWT)

### 4.2 DTOs для Queries
- [ ] `GetProjectsQuery`:
  - OwnerId? (optional)
  - MemberId? (optional)
  - Search? (optional)
  - IsPublic? (optional)
  - Page (default 1)
  - PageSize (default 20)
- [ ] `GetProjectByIdQuery`:
  - ProjectId (required)
- [ ] `GetProjectMembersQuery`:
  - ProjectId (required)
- [ ] `GetProjectHistoryQuery`:
  - ProjectId (required)
  - Limit (default 50, max 100)

### 4.3 Response DTOs
- [ ] `ProjectDto`:
  - Id, OwnerId, Name, Description, Language, IsPublic, CreatedAt, UpdatedAt
- [ ] `ProjectMemberDto`:
  - Id, ProjectId, UserId, Role, Permissions, JoinedAt
- [ ] `ProjectHistoryDto`:
  - Id, ProjectId, ActorId, Action, Details, CreatedAt
- [ ] `ProjectInviteDto`:
  - Id, ProjectId, InviterId, InviteeEmail, Status, SentAt, ExpiresAt
- [ ] `PagedResult<T>`:
  - Items, TotalCount, Page, PageSize, TotalPages

### 4.4 Validators (FluentValidation)
- [ ] `CreateProjectCommandValidator`
- [ ] `UpdateProjectCommandValidator`
- [ ] `AddProjectMemberCommandValidator`
- [ ] `InviteMemberCommandValidator`
- [ ] `GetProjectsQueryValidator`

---

## Этап 5: Application - UseCases / Handlers

### 5.1 Project UseCases
- [ ] `CreateProjectCommandHandler`:
  - Валидация команды
  - Создание проекта
  - Добавление owner как Admin
  - Запись в историю
  - Публикация события `ProjectCreatedEvent`
  - Возврат ProjectDto
- [ ] `GetProjectsQueryHandler`:
  - Проверка прав доступа
  - Фильтрация и пагинация
  - Возврат PagedResult<ProjectDto>
- [ ] `GetProjectByIdQueryHandler`:
  - Проверка прав доступа (IsPublic или member)
  - Возврат ProjectDto
- [ ] `UpdateProjectCommandHandler`:
  - Проверка прав (owner или admin)
  - Обновление полей
  - Запись в историю (изменения)
  - Публикация события `ProjectUpdatedEvent`
- [ ] `DeleteProjectCommandHandler`:
  - Проверка прав (только owner)
  - Soft delete
  - Запись в историю
  - Публикация события `ProjectDeletedEvent`

### 5.2 Member UseCases
- [ ] `AddProjectMemberCommandHandler`:
  - Проверка прав (owner или admin)
  - Проверка, что пользователь не уже участник
  - Добавление участника
  - Запись в историю
  - Публикация события `ProjectMemberAddedEvent`
- [ ] `RemoveProjectMemberCommandHandler`:
  - Проверка прав (owner или admin, нельзя удалить owner)
  - Удаление участника
  - Запись в историю
  - Публикация события `ProjectMemberRemovedEvent`
- [ ] `UpdateMemberRoleCommandHandler`:
  - Проверка прав (owner или admin)
  - Обновление роли
  - Запись в историю
- [ ] `GetProjectMembersQueryHandler`:
  - Проверка прав доступа
  - Возврат списка участников

### 5.3 Invite UseCases
- [ ] `InviteMemberCommandHandler`:
  - Проверка прав (owner или admin)
  - Генерация токена
  - Создание инвайта
  - Отправка email (через очередь)
  - Запись в историю
- [ ] `AcceptInviteCommandHandler`:
  - Валидация токена
  - Проверка срока действия
  - Добавление участника
  - Обновление статуса инвайта
  - Запись в историю

### 5.4 History UseCases
- [ ] `GetProjectHistoryQueryHandler`:
  - Проверка прав доступа
  - Получение истории с лимитом
  - Возврат списка ProjectHistoryDto

### 5.5 Permission Service
- [ ] `IPermissionService`:
  - `CanManageProject(Guid projectId, Guid userId)`
  - `CanManageMembers(Guid projectId, Guid userId)`
  - `CanEditFiles(Guid projectId, Guid userId)`
  - `CanViewProject(Guid projectId, Guid userId)`
  - `GetUserRole(Guid projectId, Guid userId)`
- [ ] Реализация `PermissionService`

---

## Этап 6: Infrastructure - RabbitMQ интеграция

### 6.1 Настройка RabbitMQ
- [ ] Добавить зависимость на `Shared.Infrastructure`
- [ ] Настроить `AddRabbitMQMessaging` в Program.cs
- [ ] Настроить appsettings.json (HostName, Port, UserName, Password)

### 6.2 Публикация событий
- [ ] Инжектировать `IEventPublisher` в UseCases
- [ ] Публиковать `ProjectCreatedEvent` после создания
- [ ] Публиковать `ProjectUpdatedEvent` после обновления
- [ ] Публиковать `ProjectDeletedEvent` после удаления
- [ ] Публиковать `ProjectMemberAddedEvent` после добавления участника
- [ ] Публиковать `ProjectMemberRemovedEvent` после удаления участника

### 6.3 Обработка событий (если нужно)
- [ ] Настроить `IProcessedEventsRepository`
- [ ] Зарегистрировать обработчики (если ProjectService должен слушать события)

---

## Этап 7: Infrastructure - SignalR Hub

### 7.1 Создание Hub
- [ ] `ProjectHub`:
  - `JoinProject(Guid projectId)` - подключение к группе `project:{projectId}`
  - `LeaveProject(Guid projectId)` - отключение от группы
  - Методы для отправки событий клиентам:
    - `ProjectUpdated(ProjectUpdatedEvent)`
    - `MemberAdded(ProjectMemberAddedEvent)`
    - `MemberRemoved(ProjectMemberRemovedEvent)`

### 7.2 Настройка SignalR
- [ ] Добавить SignalR в Program.cs
- [ ] Настроить Redis backplane (для масштабирования)
- [ ] Настроить авторизацию Hub (JWT)
- [ ] Настроить CORS (если нужно)

### 7.3 Интеграция с UseCases
- [ ] После обновления проекта - отправка через Hub
- [ ] После добавления/удаления участника - отправка через Hub

---

## Этап 8: API - Controllers

### 8.1 ProjectsController
- [ ] `POST /api/v1/projects` - CreateProject
  - [Authorize]
  - Body: CreateProjectCommand
  - Returns: 201 Created + Location header
- [ ] `GET /api/v1/projects` - GetProjects
  - Query params: ownerId?, memberId?, search?, isPublic?, page?, size?
  - Returns: 200 OK + PagedResult<ProjectDto>
- [ ] `GET /api/v1/projects/{projectId}` - GetProjectById
  - Returns: 200 OK + ProjectDto или 404
- [ ] `PATCH /api/v1/projects/{projectId}` - UpdateProject
  - [Authorize]
  - Body: UpdateProjectCommand (partial)
  - Returns: 200 OK + ProjectDto
- [ ] `DELETE /api/v1/projects/{projectId}` - DeleteProject
  - [Authorize]
  - Returns: 204 No Content

### 8.2 ProjectMembersController
- [ ] `POST /api/v1/projects/{projectId}/members` - AddMember
  - [Authorize]
  - Body: AddProjectMemberCommand
  - Returns: 201 Created
- [ ] `GET /api/v1/projects/{projectId}/members` - GetMembers
  - Returns: 200 OK + List<ProjectMemberDto>
- [ ] `DELETE /api/v1/projects/{projectId}/members/{userId}` - RemoveMember
  - [Authorize]
  - Returns: 204 No Content
- [ ] `PATCH /api/v1/projects/{projectId}/members/{userId}/role` - UpdateRole
  - [Authorize]
  - Body: UpdateMemberRoleCommand
  - Returns: 200 OK + ProjectMemberDto

### 8.3 ProjectHistoryController
- [ ] `GET /api/v1/projects/{projectId}/history` - GetHistory
  - Query params: limit? (default 50, max 100)
  - Returns: 200 OK + List<ProjectHistoryDto>

### 8.4 ProjectInvitesController
- [ ] `POST /api/v1/projects/{projectId}/invites` - InviteMember
  - [Authorize]
  - Body: InviteMemberCommand
  - Returns: 201 Created
- [ ] `POST /api/v1/projects/invites/accept` - AcceptInvite
  - [Authorize]
  - Body: AcceptInviteCommand
  - Returns: 200 OK

---

## Этап 9: API - Middleware и Error Handling

### 9.1 Error Response Contract
- [ ] Создать `ErrorResponse`:
  ```csharp
  {
    "error": "BusinessError",
    "code": "PROJECT_NAME_EMPTY",
    "message": "Project name cannot be empty",
    "details": { "name": "required" }
  }
  ```

### 9.2 Exception Handlers
- [ ] `GlobalExceptionHandler` middleware:
  - Обработка `ProjectNotFoundException` -> 404
  - Обработка `ProjectAccessDeniedException` -> 403
  - Обработка `ValidationException` -> 422
  - Обработка `InvalidProjectOperationException` -> 400
  - Обработка общих исключений -> 500

### 9.3 Validation
- [ ] Настроить FluentValidation
- [ ] Автоматическая валидация команд через `IValidatableObject` или middleware

---

## Этап 10: API - Authorization

### 10.1 JWT Authentication
- [ ] Настроить JWT authentication в Program.cs
- [ ] Настроить валидацию токена (issuer, audience, public key)
- [ ] Извлечение UserId из claims

### 10.2 Authorization Policies
- [ ] `ProjectOwnerPolicy` - только owner
- [ ] `ProjectAdminPolicy` - owner или admin
- [ ] `ProjectMemberPolicy` - любой участник
- [ ] `ProjectViewerPolicy` - участник или публичный проект

### 10.3 Authorization Handlers
- [ ] `ProjectAuthorizationHandler`:
  - Проверка прав на основе роли участника
  - Использование `IPermissionService`

---

## Этап 11: API - Program.cs настройка

### 11.1 Dependency Injection
- [ ] Регистрация DbContext (PostgreSQL)
- [ ] Регистрация репозиториев
- [ ] Регистрация UseCases/Handlers
- [ ] Регистрация `IPermissionService`
- [ ] Регистрация `IEventPublisher`
- [ ] Регистрация SignalR
- [ ] Регистрация FluentValidation

### 11.2 Middleware
- [ ] Exception handling middleware
- [ ] Correlation ID middleware
- [ ] Request logging middleware

### 11.3 Swagger/OpenAPI
- [ ] Настроить Swagger
- [ ] Добавить JWT авторизацию в Swagger
- [ ] Добавить примеры запросов/ответов

---

## Этап 12: Кэширование (Redis)

### 12.1 Настройка Redis
- [ ] Добавить `StackExchange.Redis`
- [ ] Настроить подключение в appsettings.json
- [ ] Регистрация `IDistributedCache`

### 12.2 Кэширование проектов
- [ ] Кэшировать `GetProjectById` (TTL 5 минут)
- [ ] Кэшировать `GetProjects` (TTL 2 минуты)
- [ ] Инвалидация кэша при обновлении/удалении проекта

---

## Этап 13: Логирование и Observability

### 13.1 Serilog
- [ ] Настроить Serilog
- [ ] Structured logging с correlationId, userId, projectId
- [ ] Логирование в консоль и файл (или Seq/Elasticsearch)

### 13.2 OpenTelemetry (опционально)
- [ ] Настроить трассировку
- [ ] Spans для HTTP запросов
- [ ] Spans для RabbitMQ публикации
- [ ] Spans для DB запросов

### 13.3 Метрики (опционально)
- [ ] Количество запросов
- [ ] Количество ошибок
- [ ] Latency DB запросов
- [ ] Успешность публикации событий

---

## Этап 14: Тестирование

### 14.1 Unit Tests
- [ ] Тесты для UseCases (моки репозиториев)
- [ ] Тесты для Validators
- [ ] Тесты для PermissionService

### 14.2 Integration Tests
- [ ] Тесты с Testcontainers (PostgreSQL, RabbitMQ)
- [ ] Тесты API endpoints
- [ ] Тесты публикации событий

### 14.3 Contract Tests
- [ ] Тесты формата событий
- [ ] Тесты совместимости версий

---

## Этап 15: Docker и CI/CD

### 15.1 Dockerfile
- [ ] Multi-stage build
- [ ] Маленький образ (alpine или distroless)
- [ ] Настройка для .NET 9

### 15.2 docker-compose
- [ ] Добавить ProjectService в docker-compose
- [ ] Настроить зависимости (PostgreSQL, RabbitMQ, Redis)
- [ ] Настроить volumes для данных

### 15.3 CI/CD
- [ ] GitHub Actions / GitLab CI
- [ ] Build и тесты
- [ ] Запуск миграций (idempotent)
- [ ] Push Docker image
- [ ] Deploy в Kubernetes (если нужно)

---

## Этап 16: Документация

### 16.1 API Documentation
- [ ] Swagger annotations
- [ ] Примеры запросов/ответов
- [ ] Описание ошибок

### 16.2 README
- [ ] Описание сервиса
- [ ] Инструкции по запуску
- [ ] Описание endpoints
- [ ] Описание событий

---

## Приоритеты реализации

### 🔴 Критично (MVP)
1. Этап 1: Обновление Entities
2. Этап 2: EF Core конфигурации и миграции
3. Этап 3: Repositories
4. Этап 4: DTOs и Validators
5. Этап 5: UseCases (базовые: Create, Get, Update, Delete)
6. Этап 6: RabbitMQ интеграция (публикация событий)
7. Этап 8: API Controllers (базовые endpoints)
8. Этап 9: Error Handling
9. Этап 10: Authorization
10. Этап 11: Program.cs настройка

### 🟡 Важно (после MVP)
1. Этап 5: UseCases (Members, Invites, History)
2. Этап 7: SignalR Hub
3. Этап 12: Кэширование
4. Этап 13: Логирование

### 🟢 Опционально (можно позже)
1. Этап 14: Тестирование (можно начать раньше)
2. Этап 15: Docker и CI/CD
3. Этап 16: Документация

---

## Вопросы для уточнения

1. **ID формат**: GUID или ULID? (в спецификации упомянут ULID, но сейчас используется Guid)
2. **Role vs Permissions**: Использовать строковые роли (Owner, Admin, Contributor, Reader) или битовые флаги Permissions?
3. **Description в Project**: Нужно ли поле Description? (в спецификации есть, в Entity нет)
4. **Email для инвайтов**: Как получать email пользователя? Через IdentityService?
5. **Idempotency**: Нужны ли idempotency keys для CreateProject?
6. **Soft delete**: Глобальный фильтр EF Core или ручная проверка в запросах?
7. **Search**: Использовать PostgreSQL trigram или полнотекстовый поиск?
8. **SignalR**: Нужен ли сразу или можно добавить позже?

---

## Оценка времени

- **Этап 1-2**: 1-2 дня (Entities + EF Configurations)
- **Этап 3**: 1 день (Repositories)
- **Этап 4**: 1 день (DTOs + Validators)
- **Этап 5**: 3-4 дня (UseCases)
- **Этап 6**: 1 день (RabbitMQ)
- **Этап 7**: 1-2 дня (SignalR)
- **Этап 8**: 2 дня (Controllers)
- **Этап 9-10**: 1-2 дня (Error Handling + Auth)
- **Этап 11**: 1 день (Program.cs)
- **Этап 12-13**: 1-2 дня (Cache + Logging)
- **Этап 14**: 2-3 дня (Tests)
- **Этап 15-16**: 1-2 дня (Docker + Docs)

**Итого MVP**: ~10-12 дней
**Итого полная версия**: ~15-18 дней

