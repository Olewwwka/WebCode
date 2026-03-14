# Роадмап разработки WebCode Platform

## 📋 Содержание

1. [Глобальные правила и стандарты](#глобальные-правила-и-стандарты)
2. [Архитектура проекта](#архитектура-проекта)
3. [Технические стандарты](#технические-стандарты)
4. [Контракты между сервисами](#контракты-между-сервисами)
5. [Поэтапный план реализации](#поэтапный-план-реализации)
6. [Процессы разработки](#процессы-разработки)
7. [Инфраструктура](#инфраструктура)

---

## 🎯 Глобальные правила и стандарты

### 1. Структура проекта

```
WebCode/
├── backend/                    # Все микросервисы и инфраструктура
│   ├── services/               # Микросервисы
│   │   ├── IdentityService/    # Clean Architecture
│   │   ├── ProjectService/    # Clean Architecture
│   │   ├── SubscriptionService/# Clean Architecture
│   │   ├── FileService/       # Упрощенная архитектура
│   │   ├── CommunicationService/ # Упрощенная архитектура
│   │   ├── NotificationService/  # Event-driven
│   │   ├── LogService/        # Event-driven
│   │   ├── CollaborationService/  # Специализированная
│   │   └── RunnerService/     # Специализированная + Worker
│   ├── gateway/                # API Gateway (YARP)
│   ├── shared/                 # Общие библиотеки
│   │   ├── Shared.Core/       # Общие модели, константы
│   │   ├── Shared.Infrastructure/ # Общие инфраструктурные компоненты
│   │   └── Shared.Contracts/  # Контракты между сервисами
│   └── infrastructure/         # Docker Compose, конфиги
│
└── frontend/                   # Angular приложение
    └── src/app/
        ├── features/          # Feature modules
        ├── shared/            # Shared components
        ├── core/              # Core services, guards
        └── layouts/           # Layout components
```

### 2. Идентификаторы

**Стандарт: GUID (System.Guid)**

- Все ID в системе используют `Guid`
- Формат: `xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx`
- Генерация: `Guid.NewGuid()` на бэкенде
- Причины: стандарт .NET, совместимость, достаточная уникальность

### 3. Именование

#### Backend (C#)
- **Классы**: PascalCase (`ProjectService`, `CreateProjectCommand`)
- **Методы**: PascalCase (`GetProjectById`, `CreateProjectAsync`)
- **Переменные**: camelCase (`projectId`, `userName`)
- **Константы**: PascalCase (`MaxProjectNameLength`)
- **Интерфейсы**: `I` + PascalCase (`IProjectRepository`)
- **Файлы**: соответствуют имени класса

#### Frontend (TypeScript)
- **Классы/Interfaces**: PascalCase (`Project`, `ProjectService`)
- **Переменные/Функции**: camelCase (`projectId`, `getProjects()`)
- **Константы**: UPPER_SNAKE_CASE (`MAX_FILE_SIZE`)
- **Компоненты**: kebab-case в файлах (`project-list.component.ts`)

#### API Endpoints
- **REST**: `/api/{service}/{resource}` (множественное число)
  - `GET /api/projects`
  - `POST /api/projects`
  - `GET /api/projects/{id}`
  - `PATCH /api/projects/{id}`
  - `DELETE /api/projects/{id}`
- **SignalR Hubs**: `/hubs/{hub-name}`
  - `/hubs/presence`
  - `/hubs/project/{projectId}`
  - `/hubs/collab/{projectId}`

### 4. Версионирование API

**Стратегия: URL Versioning**

- Формат: `/api/v1/projects`, `/api/v2/projects`
- Текущая версия: `v1`
- Правила:
  - Breaking changes → новая версия
  - Non-breaking changes → текущая версия
  - Минимум 6 месяцев поддержки старой версии

---

## 🏗️ Архитектура проекта

### Архитектурные паттерны по сервисам

| Сервис | Архитектура | Слои | Обоснование |
|--------|------------|------|-------------|
| **IdentityService** | Clean Architecture | API + Application + Core + Infrastructure | Сложная доменная логика, безопасность |
| **ProjectService** | Clean Architecture | API + Application + Core + Infrastructure | Бизнес-правила, права доступа |
| **SubscriptionService** | Clean Architecture | API + Application + Core + Infrastructure | Сложная логика биллинга |
| **FileService** | Упрощенная | API + Application + Infrastructure | Простая логика, интеграция с MinIO |
| **CommunicationService** | Упрощенная | API + Application + Infrastructure | CRUD + SignalR |
| **NotificationService** | Event-driven | API + Application + Infrastructure | Обработка событий, RabbitMQ Consumer |
| **LogService** | Event-driven | API + Application + Infrastructure | Агрегация логов |
| **CollaborationService** | Специализированная | API + Application + Infrastructure | SignalR Hub, CRDT/OT, Redis |
| **RunnerService** | Специализированная | API + Application + Infrastructure + Worker | Docker/Kubernetes, очереди задач |

### Структура слоев (Clean Architecture)

```
ServiceName/
├── ServiceName.API/              # Presentation Layer
│   ├── Controllers/
│   ├── Extensions/
│   ├── Middlewares/
│   ├── SignalR/ (если нужно)
│   ├── Program.cs
│   └── appsettings.json
│
├── ServiceName.Application/      # Application Layer
│   ├── UseCases/
│   │   ├── Commands/
│   │   ├── CommandHandlers/
│   │   ├── Queries/
│   │   └── QueryHandlers/
│   ├── Contracts/
│   │   ├── Requests/
│   │   └── Responses/
│   ├── Mappers/
│   └── EventHandlers/ (для event-driven)
│
├── ServiceName.Core/              # Domain Layer
│   ├── Entities/
│   ├── Enums/
│   ├── Abstractions/
│   │   └── Repositories/
│   ├── Exceptions/
│   └── Constants/
│
└── ServiceName.Infrastructure/    # Infrastructure Layer
    ├── Data/
    │   └── ServiceNameDbContext.cs
    ├── Configurations/
    ├── Repositories/
    └── Services/ (внешние интеграции)
```

---

## 🔧 Технические стандарты

### 1. Шина сообщений (RabbitMQ)

#### 1.1 Транспорт

**Стандарт: RabbitMQ**

- Используется для событий между микросервисами
- Kafka не используется (не нужен стриминг аналитики)
- Формат: JSON (читаемый, дебажный)

#### 1.2 Формат сообщений (Envelope)

**Стандартная структура для всех сервисов:**

```json
{
  "eventId": "uuid",
  "timestamp": "2025-12-07T12:34:56Z",
  "producer": "ProjectService",
  "type": "project.created",
  "schemaVersion": 1,
  "payload": {
    "projectId": "uuid",
    "ownerId": "uuid",
    "name": "string",
    "language": "string",
    "isPublic": true,
    "createdAt": "timestamp"
  }
}
```

**Поля:**
- `eventId` - UUID, для идемпотентности
- `timestamp` - когда событие реально произошло (не время обработки)
- `producer` - имя сервиса, публикующего событие
- `type` - каноническое имя события
- `schemaVersion` - версия контракта (для обратной совместимости)
- `payload` - полезная нагрузка (зависит от типа события)

#### 1.3 Топология RabbitMQ

**Exchanges (тип: topic):**

| Exchange | Тип | Описание |
|----------|-----|----------|
| `project.events` | topic | События проектов, участников, файлов |
| `file.events` | topic | События файлов (альтернатива, если нужна отдельная шина) |
| `subscription.events` | topic | События подписок и платежей |

**Почему topic:**
- Гибкая маршрутизация
- Можно подписываться на `project.*` или `project.member.*`
- Direct - слишком жесткий, Fanout - слишком шумный

#### 1.4 Routing Keys

**Формат: `{entity}.{action}`**

**События проектов:**
- `project.created`
- `project.updated`
- `project.deleted`
- `project.member.added`
- `project.member.removed`
- `project.member.role.changed`

**События файлов:**
- `project.file.added`
- `project.file.deleted`
- `project.file.updated`
- `project.file.moved`

**События подписок:**
- `subscription.started`
- `subscription.ended`
- `subscription.renewed`
- `payment.success`
- `payment.failed`

**События сообщений:**
- `message.created`
- `message.edited`
- `message.deleted`

**События задач:**
- `job.created`
- `job.started`
- `job.finished`
- `job.failed`

**События пользователей:**
- `user.registered`
- `user.updated`
- `user.blocked`

#### 1.5 Очереди

**Правило: каждый сервис создаёт свою собственную очередь**

| Сервис | Очередь | Binding | Routing Key |
|--------|---------|---------|-------------|
| **FileService** | `filesvc.project-events` | `project.events` | `project.*` |
| **CommunicationService** | `commsvc.chat-events` | `project.events` | `project.member.*` |
| **NotificationService** | `notifsvc.all-events` | `project.events` | `*` |
| **NotificationService** | `notifsvc.subscription-events` | `subscription.events` | `*` |
| **LogService** | `logsvc.all-events` | `project.events` | `*` |
| **LogService** | `logsvc.subscription-events` | `subscription.events` | `*` |
| **ProjectService** | `projectsvc.file-events` | `project.events` | `project.file.*` |

**Причины:**
- Избегаем конфликтов между сервисами
- Каждый сервис обрабатывает сообщения независимо
- Легче масштабировать и мониторить

#### 1.6 Idempotency (Идемпотентность)

**Обязательно для всех consumers**

**Таблица обработанных событий:**

```sql
CREATE TABLE processed_events (
    event_id UUID PRIMARY KEY,
    handled_at TIMESTAMPTZ NOT NULL,
    consumer_service TEXT NOT NULL,
    event_type TEXT NOT NULL,
    created_at TIMESTAMPTZ DEFAULT NOW()
);

CREATE INDEX idx_processed_events_service ON processed_events(consumer_service, handled_at);
```

**Логика:**
1. Consumer получает событие
2. Проверяет наличие `eventId` в `processed_events`
3. Если есть → игнорирует (уже обработано)
4. Если нет → обрабатывает и сохраняет `eventId`

**Без этого:** архитектура рано или поздно уронит данные (дубликаты, рассинхрон)

#### 1.7 Гарантии доставки

**Стратегия: At-Least-Once Delivery**

- RabbitMQ гарантирует доставку минимум один раз
- Возможны дубликаты → нужна дедупликация на consumer-side
- Реализуется через таблицу `processed_events`

#### 1.8 Outbox Pattern (обязательно)

**Проблема:** запись в БД прошла, событие не ушло → рассинхрон

**Решение: Outbox Pattern**

**Схема:**
1. Записываем событие в таблицу `outbox_events` в той же транзакции
2. Фиксируем транзакцию БД
3. Фоновый worker читает `outbox_events` и публикует в RabbitMQ
4. Отмечает событие как опубликованное

**Таблица outbox:**

```sql
CREATE TABLE outbox_events (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    event_id UUID NOT NULL,
    event_type TEXT NOT NULL,
    producer TEXT NOT NULL,
    payload JSONB NOT NULL,
    schema_version INT NOT NULL DEFAULT 1,
    created_at TIMESTAMPTZ DEFAULT NOW(),
    published_at TIMESTAMPTZ,
    retry_count INT DEFAULT 0,
    status TEXT DEFAULT 'pending' -- pending, published, failed
);

CREATE INDEX idx_outbox_events_status ON outbox_events(status, created_at) WHERE status = 'pending';
```

**Worker процесс:**
- Читает неопубликованные события (`status = 'pending'`)
- Публикует в RabbitMQ
- Обновляет `status = 'published'`, `published_at = NOW()`
- При ошибке: увеличивает `retry_count`, при превышении лимита → `status = 'failed'`

#### 1.9 Схемы событий (Event Contracts)

**Каждое событие имеет чётко определённый payload**

**project.created:**
```json
{
  "projectId": "uuid",
  "ownerId": "uuid",
  "name": "string",
  "language": "string",
  "isPublic": true,
  "createdAt": "timestamp"
}
```

**project.member.added:**
```json
{
  "projectId": "uuid",
  "userId": "uuid",
  "role": "Admin|Editor|Viewer",
  "addedAt": "timestamp",
  "addedBy": "uuid"
}
```

**project.file.added:**
```json
{
  "fileId": "uuid",
  "projectId": "uuid",
  "filename": "string",
  "path": "folderA/folderB/",
  "size": 123456,
  "mimeType": "text/plain",
  "uploaderId": "uuid",
  "createdAt": "timestamp"
}
```

**message.created:**
```json
{
  "messageId": "uuid",
  "projectId": "uuid",
  "senderId": "uuid",
  "content": "string",
  "type": "text|file|code",
  "createdAt": "timestamp"
}
```

**job.finished:**
```json
{
  "jobId": "uuid",
  "projectId": "uuid",
  "status": "success|failed",
  "exitCode": 0,
  "logsMinioKey": "jobs/{jobId}/logs.txt",
  "finishedAt": "timestamp"
}
```

**Правила:**
- Контракты стабильны
- Версия схемы (`schemaVersion`) инкрементируется только при breaking changes
- Обратная совместимость обязательна

#### 1.10 Dead Letter Queue (DLQ)

**Каждая очередь должна иметь DLQ:**

| Очередь | DLQ |
|---------|-----|
| `filesvc.project-events` | `filesvc.project-events.dlq` |
| `commsvc.chat-events` | `commsvc.chat-events.dlq` |
| `notifsvc.all-events` | `notifsvc.all-events.dlq` |
| `projectsvc.file-events` | `projectsvc.file-events.dlq` |

**Настройки:**
- TTL для ретраев: 3 попытки
- Exponential backoff: 1s, 2s, 4s
- После 3 попыток → в DLQ
- Мониторинг DLQ обязателен

#### 1.11 Мониторинг шины

**Метрики (Prometheus + Grafana):**

- Количество сообщений в очереди
- Скорость обработки (messages/second)
- Количество ошибок
- Consumer lag (задержка обработки)
- Доля DLQ (процент сообщений в DLQ)
- Время обработки события (latency)

**Алерты:**
- Очередь > 1000 сообщений
- Consumer lag > 5 минут
- DLQ > 10% от общей очереди
- Ошибки обработки > 5% за последний час

#### 1.12 Сетевая модель

**Доступность RabbitMQ:**
- ✅ Доступен для всех backend-сервисов
- ❌ НЕ доступен для фронтенда
- Отдельное пространство (namespace) в Kubernetes
- Внутренний порт: `5672`
- Management UI: `15672` (только для админов)

### 2. Формат ошибок (Error Response Contract)

**Стандартный формат:**

```json
{
  "error": {
    "code": "PROJECT_NOT_FOUND",
    "message": "Project with id {projectId} was not found",
    "details": {
      "projectId": "guid"
    },
    "timestamp": "2025-01-15T10:30:00Z",
    "correlationId": "guid"
  }
}
```

**HTTP коды:**
- `200` - Success
- `201` - Created
- `400` - Bad Request (валидация)
- `401` - Unauthorized (нет токена)
- `403` - Forbidden (нет прав)
- `404` - Not Found
- `409` - Conflict (дубликат, конфликт состояния)
- `422` - Unprocessable Entity (бизнес-валидация)
- `500` - Internal Server Error
- `503` - Service Unavailable

**Коды ошибок (Business Codes):**
- Формат: `{SERVICE}_{ERROR_TYPE}`
- Примеры:
  - `PROJECT_NOT_FOUND`
  - `PROJECT_ACCESS_DENIED`
  - `PROJECT_NAME_REQUIRED`
  - `FILE_UPLOAD_FAILED`
  - `MEMBER_ALREADY_EXISTS`

### 3. Авторизация между сервисами

**Стратегия: Internal JWT + API Keys**

- **User-to-Service**: JWT Access Token (15-60 мин)
- **Service-to-Service**: Internal JWT с `service` claim
- **Fallback**: API Keys для критичных операций

**Проверка прав:**
- Централизованная проверка через IdentityService (для пользователей)
- Локальная проверка через ProjectService (для проектов)
- Кэширование прав в Redis (TTL: 5 минут)

### 4. Базы данных и миграции

**Стандарт:**
- Каждый сервис → своя схема PostgreSQL
- Именование схем: `{service_name}_schema`
- Миграции: через EF Core Migrations

**Naming миграций:**
```
{YYYYMMDD}_{HHmmss}_{Description}
Пример: 20250115_103000_AddProjectHistoryTable
```

**Правила:**
- Миграции только через CI/CD в продакшене
- Локально можно создавать миграции
- Откат миграций запрещен в продакшене (только forward)
- Каждая миграция должна быть идемпотентной

### 5. Права доступа (RBAC)

**Уровни доступа:**

| Уровень | Права | Описание |
|---------|-------|----------|
| **Owner** | Все права | Владелец проекта |
| **Admin** | Управление участниками, настройки | Администратор проекта |
| **Editor** | Редактирование кода, файлов | Редактор |
| **Viewer** | Просмотр | Только чтение |

**Матрица прав:**

| Действие | Owner | Admin | Editor | Viewer |
|----------|-------|-------|--------|--------|
| Удалить проект | ✅ | ❌ | ❌ | ❌ |
| Изменить настройки | ✅ | ✅ | ❌ | ❌ |
| Добавить участника | ✅ | ✅ | ❌ | ❌ |
| Удалить участника | ✅ | ✅ | ❌ | ❌ |
| Редактировать код | ✅ | ✅ | ✅ | ❌ |
| Загрузить файл | ✅ | ✅ | ✅ | ❌ |
| Запустить код | ✅ | ✅ | ✅ | ❌ |
| Просматривать | ✅ | ✅ | ✅ | ✅ |
| Читать чат | ✅ | ✅ | ✅ | ✅ |
| Писать в чат | ✅ | ✅ | ✅ | ✅ |

**Проверка прав:**
- Централизованно через ProjectService
- Кэш в Redis (TTL: 5 минут)
- Fallback на прямую проверку в БД

### 6. Логирование и трассировка

**Стандарт:**
- **Логирование**: Serilog с structured logging
- **Трассировка**: OpenTelemetry (Jaeger)
- **Correlation ID**: обязателен для всех запросов

**Формат лога:**
```json
{
  "timestamp": "2025-01-15T10:30:00Z",
  "level": "Information",
  "message": "Project created",
  "correlationId": "guid",
  "service": "ProjectService",
  "userId": "guid",
  "projectId": "guid",
  "properties": {}
}
```

**Уровни:**
- `Trace` - детальная отладка
- `Debug` - отладочная информация
- `Information` - информационные события
- `Warning` - предупреждения
- `Error` - ошибки
- `Critical` - критические ошибки

### 7. Хранение секретов

**Стратегия:**
- **Локально**: `.env` файлы (в `.gitignore`)
- **Development**: `.env.development` (можно в репозитории с примером)
- **Production**: Kubernetes Secrets / HashiCorp Vault

**Запрещено:**
- ❌ Коммитить секреты в Git
- ❌ Хардкодить пароли/токены
- ❌ Использовать один секрет для всех окружений

### 8. Ограничения платформы (Quotas)

**Лимиты по подпискам:**

| Ресурс | Free | Basic | Pro | Enterprise |
|--------|------|-------|-----|------------|
| Проектов | 3 | 10 | 50 | Unlimited |
| Участников/проект | 2 | 5 | 20 | Unlimited |
| Размер файла | 10 MB | 50 MB | 200 MB | 1 GB |
| Job'ов/день | 10 | 50 | 200 | Unlimited |
| CPU/Job | 0.5 | 1 | 2 | 4 |
| RAM/Job | 512 MB | 1 GB | 2 GB | 4 GB |
| История проекта | 30 дней | 90 дней | 1 год | Unlimited |

**Проверка лимитов:**
- SubscriptionService хранит лимиты
- ProjectService проверяет при создании проекта
- RunnerService проверяет при запуске job'а
- FileService проверяет при загрузке файла

### 9. Формат snapshot'ов (CollaborationService)

**Стандарт: JSON + Gzip**

```json
{
  "version": 1,
  "projectId": "guid",
  "timestamp": "2025-01-15T10:30:00Z",
  "content": {
    "files": {
      "main.py": {
        "content": "code here",
        "language": "python"
      }
    }
  },
  "metadata": {
    "lastOperationId": "guid",
    "checksum": "sha256"
  }
}
```

- Формат: JSON
- Сжатие: Gzip
- Хранение: MinIO
- Версионирование: обязательное поле `version`

---

## 📡 Контракты между сервисами

### 1. ProjectService ↔ FileService

**FileService проверяет права через ProjectService:**

```http
GET /api/projects/{projectId}/members/{userId}
Authorization: Bearer {internal-service-token}

Response:
{
  "userId": "guid",
  "projectId": "guid",
  "permissions": "Editor",
  "hasAccess": true
}
```

**События:**
- `project.file.added` → ProjectService слушает и записывает в историю
- `project.file.deleted` → ProjectService слушает и записывает в историю

### 2. CollaborationService ↔ ProjectService

**CollaborationService проверяет доступ:**

```http
GET /api/projects/{projectId}/members/{userId}
Authorization: Bearer {internal-service-token}

Response:
{
  "userId": "guid",
  "projectId": "guid",
  "permissions": "Editor",
  "hasAccess": true
}
```

**События:**
- `project.member.added` → CollaborationService обновляет список участников
- `project.member.removed` → CollaborationService отключает пользователя

### 3. RunnerService ↔ FileService

**RunnerService получает файлы проекта:**

```http
GET /api/files/projects/{projectId}/archive
Authorization: Bearer {internal-service-token}

Response:
{
  "downloadUrl": "presigned-minio-url",
  "expiresAt": "2025-01-15T11:30:00Z"
}
```

**События:**
- `job.created` → FileService может подготовить файлы
- `job.finished` → FileService может очистить временные файлы

### 4. NotificationService ↔ Все сервисы

**NotificationService слушает события:**
- `project.created` → уведомление владельцу
- `project.member.added` → уведомление новому участнику
- `message.created` → уведомление офлайн пользователям
- `job.finished` → уведомление о завершении задачи

**API для отправки уведомлений:**

```http
POST /api/notify/send
Authorization: Bearer {internal-service-token}

Body:
{
  "userId": "guid",
  "type": "project.member.added",
  "payload": {
    "projectId": "guid",
    "projectName": "string"
  }
}
```

### 5. LogService ↔ Все сервисы

**LogService принимает логи:**

```http
POST /api/logs
Authorization: Bearer {internal-service-token}

Body:
{
  "level": "Information",
  "message": "Project created",
  "correlationId": "guid",
  "service": "ProjectService",
  "properties": {}
}
```

---

## 🗺️ Поэтапный план реализации

### Фаза 0: Подготовка инфраструктуры (1 неделя)

**Цель:** Настроить базовую инфраструктуру для разработки

#### Задачи:
1. ✅ Создать структуру `backend/` и `frontend/`
2. ✅ Переместить IdentityService в `backend/services/`
3. ✅ Настроить Docker Compose:
   - PostgreSQL (для всех сервисов)
   - MinIO (S3-совместимое хранилище)
   - RabbitMQ (для событий)
   - Redis (для кэша и pub/sub)
4. ✅ Создать Shared библиотеки:
   - `Shared.Core` - общие модели, константы
   - `Shared.Contracts` - контракты событий (DTO для всех событий)
   - `Shared.Infrastructure` - RabbitMQ клиент, Redis клиент, Outbox Pattern реализация
     - `RabbitMQPublisher` - публикация событий
     - `RabbitMQConsumer` - подписка на события
     - `OutboxWorker` - фоновый worker для публикации из outbox
     - `IdempotencyChecker` - проверка обработанных событий
5. ✅ Настроить базовые стандарты:
   - Error Response Contract
   - Event Format
   - Logging Format

**Критерии готовности:**
- [ ] Все сервисы запускаются через Docker Compose
- [ ] IdentityService работает в новой структуре
- [ ] RabbitMQ принимает и доставляет события
- [ ] Redis доступен для всех сервисов
- [ ] MinIO доступен и настроен

---

### Фаза 1: Базовая функциональность проектов (2-3 недели)

**Цель:** Реализовать создание и управление проектами

#### 1.1 ProjectService (1.5-2 недели)

**Задачи:**
1. ✅ Завершить Infrastructure слой:
   - DbContext с конфигурациями
   - Миграции
   - Репозитории (ProjectRepository, ProjectMemberRepository, ProjectHistoryRepository)
2. ✅ Реализовать Application слой:
   - Commands:
     - `CreateProjectCommand`
     - `UpdateProjectCommand`
     - `DeleteProjectCommand` (soft delete)
     - `AddProjectMemberCommand`
     - `RemoveProjectMemberCommand`
     - `UpdateMemberRoleCommand`
   - Queries:
     - `GetProjectsQuery` (с фильтрацией)
     - `GetProjectByIdQuery`
     - `GetProjectMembersQuery`
     - `GetProjectHistoryQuery`
3. ✅ Реализовать API слой:
   - `ProjectsController`
   - `ProjectMembersController`
   - Middleware для обработки ошибок
   - SignalR Hub для событий проекта
4. ✅ Интеграция с RabbitMQ:
   - Публикация событий: `project.created`, `project.updated`, `project.member.added`
   - Использование Shared.Contracts

**Критерии готовности:**
- [ ] Можно создать проект через API
- [ ] Можно получить список проектов с фильтрацией
- [ ] Можно добавить/удалить участника
- [ ] Можно изменить роль участника
- [ ] События публикуются в RabbitMQ
- [ ] История проекта записывается

#### 1.2 FileService (1 неделя)

**Задачи:**
1. ✅ Создать структуру проекта (API + Application + Infrastructure)
2. ✅ Настроить MinIO клиент
3. ✅ Реализовать Entities: `FileMetadata`
4. ✅ Реализовать UseCases:
   - `GeneratePresignedUrlCommand` (для загрузки)
   - `CompleteFileUploadCommand` (сохранение метаданных)
   - `GetFileDownloadUrlQuery` (presigned для скачивания)
   - `DeleteFileCommand`
   - `GetProjectFilesQuery` (дерево файлов)
5. ✅ Реализовать `FilesController`
6. ✅ Интеграция с ProjectService (проверка прав через HTTP)
7. ✅ Публикация событий через Outbox Pattern:
   - `project.file.added`
   - `project.file.deleted`
   - Использование Shared.Infrastructure для публикации

**Критерии готовности:**
- [ ] Можно получить presigned URL для загрузки
- [ ] Можно загрузить файл в MinIO
- [ ] Можно получить список файлов проекта
- [ ] Можно скачать файл через presigned URL
- [ ] Права доступа проверяются через ProjectService
- [ ] События публикуются в RabbitMQ

#### 1.3 Frontend - Проекты (1 неделя)

**Задачи:**
1. ✅ Создать feature `projects`:
   - Модели: `Project`, `ProjectMember`
   - Сервисы: `ProjectsService`, `ProjectMembersService`
2. ✅ Реализовать компоненты:
   - `ProjectListComponent` (список проектов)
   - `ProjectCreateComponent` (создание проекта)
   - `ProjectSettingsComponent` (настройки проекта)
   - `ProjectMembersComponent` (управление участниками)
3. ✅ Реализовать роутинг:
   - `/projects` - список
   - `/projects/create` - создание
   - `/projects/:id` - просмотр
   - `/projects/:id/settings` - настройки

**Критерии готовности:**
- [ ] Можно создать проект из UI
- [ ] Можно просмотреть список проектов
- [ ] Можно открыть проект
- [ ] Можно добавить участника
- [ ] Можно изменить настройки проекта

---

### Фаза 2: Realtime функциональность (2-3 недели)

**Цель:** Реализовать совместный редактор кода и чат

#### 2.1 CollaborationService (1.5-2 недели)

**Задачи:**
1. ✅ Создать структуру проекта
2. ✅ Реализовать SignalR Hub:
   - Подключение к проекту
   - Отправка операций (CRDT/OT)
   - Получение операций от других участников
   - Awareness (курсоры, выделения)
3. ✅ Интеграция CRDT/OT:
   - Выбор библиотеки (Yjs или custom)
   - Логика применения операций
   - Разрешение конфликтов
4. ✅ Redis Pub/Sub:
   - Синхронизация между инстансами сервиса
   - Публикация операций в Redis
   - Подписка на операции из других инстансов
5. ✅ REST API для snapshots:
   - `GET /api/collab/projects/{id}/snapshot`
   - `POST /api/collab/projects/{id}/snapshot`
6. ✅ Периодическое сохранение:
   - Автоматическое сохранение snapshot каждые 30-60 сек
   - Сохранение в MinIO
   - Метаданные в БД

**Критерии готовности:**
- [ ] Можно подключиться к редактору через SignalR
- [ ] Изменения синхронизируются между участниками
- [ ] Видны курсоры других участников
- [ ] Snapshot'ы сохраняются периодически
- [ ] Можно восстановить документ из snapshot

#### 2.2 CommunicationService (1 неделя)

**Задачи:**
1. ✅ Создать структуру проекта
2. ✅ Реализовать Entities: `Message`, `MessageFile`
3. ✅ Реализовать UseCases:
   - `SendMessageCommand`
   - `GetMessagesQuery` (с пагинацией)
   - `EditMessageCommand`
   - `DeleteMessageCommand`
   - `AttachFileCommand`
4. ✅ Реализовать SignalR Hub:
   - Подключение к чату проекта
   - Отправка сообщений в realtime
   - Получение сообщений от других участников
5. ✅ Реализовать `MessagesController`
6. ✅ Интеграция с FileService для файлов сообщений
7. ✅ Публикация событий: `message.created`

**Критерии готовности:**
- [ ] Можно отправить сообщение в чат
- [ ] Сообщения приходят в realtime
- [ ] Можно прикрепить файл к сообщению
- [ ] Можно редактировать/удалить сообщение
- [ ] История сообщений загружается с пагинацией

#### 2.3 Frontend - Редактор и Чат (1.5 недели)

**Задачи:**
1. ✅ Интеграция Monaco Editor или CodeMirror
2. ✅ Реализовать `CodeEditorComponent`:
   - Подключение к SignalR Hub
   - Синхронизация изменений
   - Отображение курсоров участников
3. ✅ Реализовать `FileTreeComponent`:
   - Дерево файлов проекта
   - Навигация по файлам
   - Открытие файла в редакторе
4. ✅ Реализовать `ChatComponent`:
   - Список сообщений
   - Отправка сообщений
   - Прикрепление файлов
5. ✅ Реализовать роутинг:
   - `/projects/:id/editor` - редактор кода
   - Интеграция с чатом в редакторе

**Критерии готовности:**
- [ ] Можно открыть файл в редакторе
- [ ] Изменения синхронизируются в realtime
- [ ] Видны курсоры других участников
- [ ] Можно отправить сообщение в чат
- [ ] Можно прикрепить файл к сообщению

---

### Фаза 3: Дополнительная функциональность (по необходимости)

#### 3.1 RunnerService (2-3 недели)

**Задачи:**
1. ✅ Создать структуру микросервиса + Worker
2. ✅ Интеграция с Docker/Kubernetes
3. ✅ RabbitMQ для очереди задач
4. ✅ Реализовать UseCases:
   - `CreateJobCommand`
   - `GetJobStatusQuery`
   - `GetJobLogsQuery`
   - `CancelJobCommand`
5. ✅ Реализовать Worker процессы
6. ✅ Sandboxing (cgroups, seccomp)
7. ✅ Интеграция с FileService для получения файлов

#### 3.2 NotificationService (1-2 недели)

**Задачи:**
1. ✅ Создать структуру проекта
2. ✅ RabbitMQ Consumer для событий:
   - Подписка на `project.events` и `subscription.events`
   - Реализация Idempotency через `processed_events`
   - Обработка событий через Event Handlers
   - Использование Shared.Infrastructure для consumer
3. ✅ Интеграция с SMTP (email)
4. ✅ Интеграция с Telegram Bot API
5. ✅ Шаблоны уведомлений
6. ✅ UseCases:
   - `SendNotificationCommand`
   - `GetUserNotificationsQuery`
   - `MarkAsReadCommand`

#### 3.3 SubscriptionService (2-3 недели)

**Задачи:**
1. ✅ Создать структуру проекта
2. ✅ Интеграция с платежными системами
3. ✅ Управление планами подписки
4. ✅ Webhook обработчики
5. ✅ UseCases:
   - `GetPlansQuery`
   - `SubscribeCommand`
   - `GetUserSubscriptionQuery`
   - `ProcessWebhookCommand`

#### 3.4 LogService (1 неделя)

**Задачи:**
1. ✅ Создать структуру проекта
2. ✅ Интеграция с ElasticSearch
3. ✅ Агрегация логов из всех сервисов
4. ✅ API для запросов логов (admin)

#### 3.5 API Gateway (1 неделя)

**Задачи:**
1. ✅ Создать Gateway проект на YARP
2. ✅ Настроить маршрутизацию к микросервисам
3. ✅ JWT валидация
4. ✅ Rate limiting
5. ✅ CORS настройки

---

## 🔄 Процессы разработки

### 1. Git Workflow

**Стратегия: Git Flow**

- `main` - продакшен код
- `develop` - разработка
- `feature/{feature-name}` - новые фичи
- `fix/{bug-name}` - исправления багов
- `hotfix/{issue-name}` - критические исправления

**Правила:**
- Все изменения через Pull Request
- Обязательный code review
- Тесты должны проходить
- CI/CD должен быть зеленым

### 2. Code Review

**Критерии:**
- Код соответствует стандартам
- Нет хардкода секретов
- Есть обработка ошибок
- Есть логирование
- Тесты написаны (где необходимо)

### 3. Тестирование

**Уровни:**
- **Unit тесты**: для бизнес-логики (UseCases)
- **Integration тесты**: для API endpoints
- **E2E тесты**: для критичных сценариев

**Покрытие:**
- Минимум 60% для Application слоя
- Критичная логика: 80%+

### 4. CI/CD

**Pipeline:**
1. Lint и форматирование
2. Build проекта
3. Unit тесты
4. Integration тесты
5. Build Docker образов
6. Push в registry
7. Deploy (staging/production)

**Окружения:**
- `development` - локальная разработка
- `staging` - тестовое окружение
- `production` - продакшен

### 5. Документация

**Обязательная документация:**
- README для каждого сервиса
- API документация (Swagger/OpenAPI)
- Описание событий в RabbitMQ
- Схемы БД

---

## 🏭 Инфраструктура

### Docker Compose структура

```yaml
version: '3.8'

services:
  postgres:
    image: postgres:16
    environment:
      POSTGRES_DB: webcode
      POSTGRES_USER: webcode
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    volumes:
      - postgres_data:/var/lib/postgresql/data
    ports:
      - "5432:5432"

  minio:
    image: minio/minio:latest
    command: server /data --console-address ":9001"
    environment:
      MINIO_ROOT_USER: ${MINIO_ROOT_USER}
      MINIO_ROOT_PASSWORD: ${MINIO_ROOT_PASSWORD}
    volumes:
      - minio_data:/data
    ports:
      - "9000:9000"
      - "9001:9001"

  rabbitmq:
    image: rabbitmq:3-management
    environment:
      RABBITMQ_DEFAULT_USER: ${RABBITMQ_USER}
      RABBITMQ_DEFAULT_PASS: ${RABBITMQ_PASSWORD}
    volumes:
      - rabbitmq_data:/var/lib/rabbitmq
    ports:
      - "5672:5672"
      - "15672:15672"

  redis:
    image: redis:7-alpine
    volumes:
      - redis_data:/data
    ports:
      - "6379:6379"

volumes:
  postgres_data:
  minio_data:
  rabbitmq_data:
  redis_data:
```

### Порты сервисов

| Сервис | Порт | Описание |
|--------|------|----------|
| IdentityService | 5067 | API |
| ProjectService | 5068 | API |
| FileService | 5069 | API |
| CommunicationService | 5070 | API |
| CollaborationService | 5071 | API |
| RunnerService | 5072 | API |
| SubscriptionService | 5073 | API |
| NotificationService | 5074 | API |
| LogService | 5075 | API |
| Gateway | 5000 | API Gateway |

---

## ✅ Чеклист перед началом разработки

- [ ] Структура `backend/` и `frontend/` создана
- [ ] IdentityService перемещен в новую структуру
- [ ] Docker Compose настроен и работает
- [ ] Shared библиотеки созданы
- [ ] Стандарты документированы
- [ ] CI/CD pipeline настроен
- [ ] Секреты настроены (не в Git)
- [ ] Swagger/OpenAPI настроен для всех сервисов

---

## 📝 Примечания

- Этот роадмап является живым документом и может обновляться
- Все изменения в стандартах должны быть согласованы
- При возникновении вопросов - обращаться к этому документу
- Каждая фаза должна быть завершена полностью перед переходом к следующей

---

**Версия документа:** 1.0  
**Последнее обновление:** 2025-01-15  
**Ответственный:** Команда разработки

