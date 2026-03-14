Приоритеты реализации микросервисов бэкенда
Текущее состояние
Реализовано:

✅ IdentityService - полностью реализован:
Аутентификация (регистрация, вход, refresh token)
Управление пользователями
Система друзей
Загрузка аватаров
SignalR Hub для присутствия (PresenceHub)
Работает на порту 5067
Частично реализовано:

⚠️ ProjectService - структура создана, но нет реализации:
Есть Entities: Project, ProjectMember, ProjectFile, ProjectHistory, ProjectInvite
Есть Enums: ProjectLanguage, ProjectMemberPermissions, ProjectActions, ProjectInviteStatus
Нет API контроллеров
Нет Application слоя (UseCases, Services)
Нет Infrastructure (DbContext, Repositories)
Program.cs пустой
Не реализовано:

❌ FileService
❌ CollaborationService
❌ CommunicationService
❌ RunnerService
❌ SubscriptionService
❌ NotificationService
❌ LogService
❌ API Gateway (YARP)
Приоритеты реализации
🔴 ПРИОРИТЕТ 1: Критически важно (MVP функциональность)
1.1 ProjectService (завершить реализацию)
Статус: Структура есть, нужна полная реализация

Что нужно сделать:

Настроить DbContext и миграции
Реализовать репозитории (ProjectRepository, ProjectMemberRepository)
Реализовать UseCases:
CreateProject
GetProjects (с фильтрацией)
GetProjectById
UpdateProject
DeleteProject (soft delete)
AddProjectMember
RemoveProjectMember
UpdateMemberRole
GetProjectHistory
Реализовать контроллеры:
ProjectsController
ProjectMembersController
Настроить SignalR для событий проекта
Интеграция с RabbitMQ для событий (project.created, project.updated, project.member.added)
Зависимости: PostgreSQL, RabbitMQ (для событий)

1.2 FileService (создать с нуля)
Статус: Не реализован

Что нужно сделать:

Создать структуру проекта (API, Application, Core, Infrastructure)
Настроить MinIO клиент
Реализовать Entities: FileMetadata
Реализовать UseCases:
GeneratePresignedUrl (для загрузки)
CompleteFileUpload (сохранение метаданных)
GetFileDownloadUrl (presigned для скачивания)
DeleteFile
GetProjectFiles (дерево файлов)
Реализовать контроллеры:
FilesController
Интеграция с ProjectService (проверка прав доступа)
Публикация событий в RabbitMQ (project.file.added, project.file.deleted)
Зависимости: MinIO, ProjectService (для проверки прав)

🟡 ПРИОРИТЕТ 2: Важно для базовой функциональности
2.1 CollaborationService (realtime редактор)
Статус: Не реализован

Что нужно сделать:

Создать структуру проекта
Реализовать SignalR Hub для редактора
Интеграция CRDT/OT библиотеки (Yjs или custom)
Redis Pub/Sub для синхронизации между инстансами
UseCases:
ApplyOperation (CRDT merge)
GetSnapshot
SaveSnapshot
REST API для snapshot'ов
Периодическое сохранение в MinIO
Зависимости: Redis, SignalR, MinIO (для snapshot'ов), ProjectService

2.2 CommunicationService (чат)
Статус: Не реализован

Что нужно сделать:

Создать структуру проекта
Реализовать Entities: Message, MessageFile
Реализовать SignalR Hub для чата проекта
UseCases:
SendMessage
GetMessages (с пагинацией)
EditMessage
DeleteMessage
AttachFile
Реализовать контроллеры:
MessagesController
Интеграция с FileService для файлов сообщений
Публикация событий в RabbitMQ (message.created)
Зависимости: PostgreSQL, SignalR, FileService, ProjectService

🟢 ПРИОРИТЕТ 3: Можно реализовать позже
3.1 RunnerService (запуск кода)
Статус: Есть WebCode.API, но нужно переделать в микросервис

Что нужно сделать:

Создать структуру микросервиса
Интеграция с Docker/Kubernetes
RabbitMQ для очереди задач
Worker процессы для выполнения кода
UseCases:
CreateJob
GetJobStatus
GetJobLogs
CancelJob
Реализовать sandboxing (cgroups, seccomp)
Интеграция с FileService для получения файлов
Зависимости: Docker/Kubernetes, RabbitMQ, FileService, MinIO

3.2 NotificationService
Статус: Не реализован

Что нужно сделать:

Создать структуру проекта
Интеграция с SMTP (email)
Интеграция с Telegram Bot API
RabbitMQ consumer для событий
Шаблоны уведомлений
UseCases:
SendNotification
GetUserNotifications
MarkAsRead
Зависимости: RabbitMQ, SMTP, Telegram API

3.3 SubscriptionService
Статус: Не реализован

Что нужно сделать:

Создать структуру проекта
Интеграция с платежными системами (Stripe/YooKassa)
Управление планами подписки
Webhook обработчики
UseCases:
GetPlans
Subscribe
GetUserSubscription
ProcessWebhook
Зависимости: Платежные системы, RabbitMQ

3.4 LogService
Статус: Не реализован

Что нужно сделать:

Создать структуру проекта
Интеграция с ElasticSearch/OpenSearch
Агрегация логов из всех сервисов
API для запросов логов (admin)
Зависимости: ElasticSearch/OpenSearch

3.5 API Gateway (YARP)
Статус: Не реализован

Что нужно сделать:

Создать Gateway проект
Настроить маршрутизацию к микросервисам
JWT валидация
Rate limiting
CORS настройки
Зависимости: Все микросервисы

Рекомендуемый порядок реализации
Фаза 1: Базовая функциональность проектов (2-3 недели)
ProjectService - завершить реализацию
FileService - создать и интегрировать
Настроить базовую инфраструктуру: PostgreSQL, MinIO, RabbitMQ
Фаза 2: Realtime функциональность (2-3 недели)
CollaborationService - редактор кода
CommunicationService - чат
Настроить Redis для pub/sub
Фаза 3: Дополнительная функциональность (по необходимости)
RunnerService - запуск кода
NotificationService - уведомления
SubscriptionService - подписки
API Gateway - единая точка входа
Инфраструктура (нужно настроить)
Обязательно для Фазы 1:
✅ PostgreSQL (уже используется в IdentityService)
❌ MinIO (S3-совместимое хранилище)
❌ RabbitMQ (для событий между сервисами)
❌ Redis (для кэша и pub/sub)
Для Фазы 2:
Redis уже нужен в Фазе 1
Для Фазы 3:
Docker/Kubernetes (для RunnerService)
ElasticSearch (для LogService)
SMTP сервер (для NotificationService)
Платежные системы (для SubscriptionService)
Вопросы для уточнения
Есть ли уже настроенная инфраструктура (MinIO, RabbitMQ, Redis)?
Какой подход к CRDT/OT для редактора предпочтителен (Yjs, custom)?
Нужен ли API Gateway сразу или можно работать напрямую с сервисами?
Есть ли требования к масштабированию (нужна ли горизонтальная масштабируемость сразу)?


backend/
├── services/
│   ├── IdentityService/          # Clean Architecture
│   ├── ProjectService/           # Clean Architecture
│   ├── SubscriptionService/      # Clean Architecture
│   ├── FileService/              # Упрощенная
│   ├── CommunicationService/      # Упрощенная
│   ├── NotificationService/       # Event-driven
│   ├── LogService/               # Event-driven
│   ├── CollaborationService/     # Специализированная
│   └── RunnerService/            # Специализированная (+ Worker)
│
├── gateway/
├── shared/
└── infrastructure/

1. Единый формат событий между микросервисами

Если не договориться сейчас, потом будешь разгребать ад.

Вопросы:

формат сообщения в RabbitMQ (JSON? Avro? Protobuf?)

структура события:
eventId, timestamp, type, payload, actor

naming convention:
project.created, project.updated, project.member.added

политика ретраев

Если это не решить сейчас, у тебя NotificationService, LogService и RunnerService будут получать разную кашу.

2. Единый стиль ошибок (error response contract)

Надо решить:

один формат ошибок:

{
    "error": "ValidationError",
    "message": "Project name cannot be empty",
    "fields": { "name": "required" }
}


коды ошибок (business codes)

HTTP-коды (422 vs 400 vs 409)

Иначе фронт захлебнётся хаосом.

3. Авторизация между сервисами (service-to-service auth)

Как сервисы будут доверять друг другу?

internal JWT?

shared secret?

API Keys?

Например:

FileService должен проверять, можно ли скачать файл

Collaboration — кто может менять код

Runner — кто вообще имеет право запускать контейнер

Если не решить — дырка как в решете.

4. Общая библиотека для DTO + events + utils

Зачем:

одни и те же модели между сервисами

единая логика токенов

переиспользуемые валидаторы

Лучше создать:
Common или SharedKernel NuGet-пакет.

Иначе всё разрастётся до копипастного ада.

5. ID-шки: GUID или ULID?

GUID — громоздкие, но привычные.
ULID — сортируемые, красивые, удобные для логов.

ОПРЕДЕЛИСЬ НАВСЕГДА.

6. Правила миграций БД

Ты будешь работать с 5–6 PostgreSQL базами.
Если не выработать порядок, будет полный бардак.

Надо решить:

миграции только через CI/CD или локально тоже?

naming:
20250111_add_project_history

отдельная схема на сервис?

В ProjectService особенно важно.

7. Схема прав доступа (RBAC)

Если это не закроешь — ProjectService развалится в момент.

Надо определить:

уровни: владелец, админ, редактор, читатель

какие права у кого:

удаление проекта

выгрузка файлов

запуск кода

приглашение участников

как проверяются права:

централизованно (через Identity)?

локально (каждый сервис сам проверяет)?

Сделай таблицу прав и живи спокойно.

8. Контракты между сервисами

Например:

ProjectService -> FileService
“дай список файлов”

CollaborationService -> ProjectService
“кто вообще имеет доступ к проекту”

RunnerService -> FileService
“дай архив проекта”

Лучше заранее описать:

endpoint’ы

схемы запросов и ответов

idempotency

Это спасёт месяцы времени.

9. Логи, трассировка, correlation-id

Будут моменты, когда что-то сломается, а ты не поймёшь где.

Прям сейчас задай правила:

каждый запрос получает correlation-id

каждый сервис логирует его

OpenTelemetry или хотя бы Serilog с Enricher'ами

А потом включишь LogService и всё станет сладко.

10. CI/CD и деплой

Если сейчас не договориться, потом будешь вручную заливать .dll на сервер.

Решить:

docker-compose для локалки

Kubernetes или Nomad для проды

GitHub Actions или GitLab CI

автоматические миграции при деплое

Это боль, но без неё микросервисы не живут.

11. Хранение секретов

Надо понять:

Vault?

Kubernetes Secrets?

.env + GitIgnore?

Секреты в гите — смерть всей системы.

12. Ограничения платформы (quotas)

Так как у тебя RunnerService:

макс число job’ов

CPU/RAM лимиты

размеры файлов

лимиты истории проекта

лимиты участников

Это надо увязать с:

SubscriptionService

ProjectService

RunnerService

13. Версионирование API

Очень важно:

v1, v2

стратегия устаревания endpoint’ов

14. Стандарты именования

Чтобы всё было единым:

ProjectService: /projects

FileService: /files

CommunicationService: /messages

CollaborationService: /editor

Определи один стиль заранее.

15. Формат snapshot’ов для CollaborationService

Если это не решить:

ты будешь менять формат каждые 3 недели

CRDT ломается

фронт не работает

Определись: JSON? бинарный Yjs snapshot? gzip?
