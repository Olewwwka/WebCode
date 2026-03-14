# Руководство по созданию структуры Backend

## Шаг 1: Создание базовой структуры папок

Создайте следующую структуру:

```
backend/
├── services/
├── gateway/
├── shared/
└── infrastructure/
```

## Шаг 2: Перемещение существующих сервисов

### 2.1 Переместить IdentityService

```bash
# Переместить из WebCode/IdentityServiece в WebCode/backend/services/IdentityService
mv IdentityServiece backend/services/IdentityService
```

### 2.2 Переместить ProjectService

```bash
# Переместить из WebCode/ProjectService в WebCode/backend/services/ProjectService
mv ProjectService backend/services/ProjectService
```

## Шаг 3: Создание Shared библиотек

### 3.1 Создать общий Solution для Shared

```bash
cd backend/shared
dotnet new sln -n Shared
```

### 3.2 Shared.Core

Создать проект:
```bash
dotnet new classlib -n Shared.Core -f net9.0
dotnet sln add Shared.Core/Shared.Core.csproj
```

Структура:
```
Shared.Core/
├── Models/
│   └── EventBase.cs
├── Constants/
│   └── EventTypes.cs
└── Shared.Core.csproj
```

### 3.3 Shared.Contracts

Создать проект:
```bash
dotnet new classlib -n Shared.Contracts -f net9.0
dotnet sln add Shared.Contracts/Shared.Contracts.csproj
```

Добавить зависимость на Shared.Core:
```bash
cd Shared.Contracts
dotnet add reference ../Shared.Core/Shared.Core.csproj
cd ..
```

Структура:
```
Shared.Contracts/
├── Events/
│   ├── ProjectCreatedEvent.cs
│   ├── ProjectMemberAddedEvent.cs
│   ├── ProjectFileAddedEvent.cs
│   └── ...
└── Shared.Contracts.csproj
```

### 3.4 Shared.Infrastructure

Создать проект:
```bash
dotnet new classlib -n Shared.Infrastructure -f net9.0
dotnet sln add Shared.Infrastructure/Shared.Infrastructure.csproj
```

Добавить зависимости:
```bash
cd Shared.Infrastructure
dotnet add package RabbitMQ.Client
dotnet add package StackExchange.Redis
dotnet add package Microsoft.EntityFrameworkCore
dotnet add reference ../Shared.Core/Shared.Core.csproj
dotnet add reference ../Shared.Contracts/Shared.Contracts.csproj
cd ..
```

Структура:
```
Shared.Infrastructure/
├── Messaging/
│   ├── RabbitMQPublisher.cs
│   ├── RabbitMQConsumer.cs
│   └── OutboxWorker.cs
├── Redis/
│   └── RedisService.cs
└── Shared.Infrastructure.csproj
```

**Итоговая структура Shared:**
```
shared/
├── Shared.sln                    # Общий solution для всех shared библиотек
├── Shared.Core/
├── Shared.Contracts/
└── Shared.Infrastructure/
```

## Шаг 4: Создание новых микросервисов

### Шаблон для Clean Architecture (IdentityService, ProjectService, SubscriptionService)

Для каждого сервиса выполнить:

```bash
cd backend/services
mkdir ServiceName
cd ServiceName

# Создать проекты
dotnet new classlib -n ServiceName.Core -f net9.0
dotnet new classlib -n ServiceName.Application -f net9.0
dotnet new classlib -n ServiceName.Infrastructure -f net9.0
dotnet new webapi -n ServiceName.API -f net9.0

# Создать solution
dotnet new sln -n ServiceName
dotnet sln add ServiceName.Core/ServiceName.Core.csproj
dotnet sln add ServiceName.Application/ServiceName.Application.csproj
dotnet sln add ServiceName.Infrastructure/ServiceName.Infrastructure.csproj
dotnet sln add ServiceName.API/ServiceName.API.csproj

# Добавить зависимости
cd ServiceName.API
dotnet add reference ../ServiceName.Application/ServiceName.Application.csproj

cd ../ServiceName.Application
dotnet add reference ../ServiceName.Core/ServiceName.Core.csproj
dotnet add package MediatR
dotnet add package AutoMapper

cd ../ServiceName.Infrastructure
dotnet add reference ../ServiceName.Core/ServiceName.Core.csproj
dotnet add package Microsoft.EntityFrameworkCore
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add reference ../../shared/Shared.Infrastructure/Shared.Infrastructure.csproj

cd ../ServiceName.Application
dotnet add reference ../../shared/Shared.Contracts/Shared.Contracts.csproj
```

### Шаблон для упрощенной архитектуры (FileService, CommunicationService)

```bash
cd backend/services
mkdir ServiceName
cd ServiceName

# Создать проекты (без Core)
dotnet new classlib -n ServiceName.Application -f net9.0
dotnet new classlib -n ServiceName.Infrastructure -f net9.0
dotnet new webapi -n ServiceName.API -f net9.0

# Создать solution
dotnet new sln -n ServiceName
dotnet sln add ServiceName.Application/ServiceName.Application.csproj
dotnet sln add ServiceName.Infrastructure/ServiceName.Infrastructure.csproj
dotnet sln add ServiceName.API/ServiceName.API.csproj

# Добавить зависимости
cd ServiceName.API
dotnet add reference ../ServiceName.Application/ServiceName.Application.csproj

cd ../ServiceName.Application
dotnet add package MediatR
dotnet add package AutoMapper
dotnet add reference ../../shared/Shared.Contracts/Shared.Contracts.csproj

cd ../ServiceName.Infrastructure
dotnet add reference ../ServiceName.Application/ServiceName.Application.csproj
dotnet add package Microsoft.EntityFrameworkCore
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add reference ../../shared/Shared.Infrastructure/Shared.Infrastructure.csproj
```

## Шаг 5: Создание Gateway

```bash
cd backend/gateway
dotnet new webapi -n Gateway.API -f net9.0
dotnet new sln -n Gateway
dotnet sln add Gateway.API/Gateway.API.csproj

cd Gateway.API
dotnet add package Yarp.ReverseProxy
```

## Шаг 6: Создание Infrastructure (Docker Compose)

```bash
cd backend/infrastructure
# Создать docker-compose.yml (см. ROADMAP.md)
```

## Шаг 7: Создание корневого Solution

```bash
cd backend
dotnet new sln -n WebCode.Backend

# Добавить все сервисы
dotnet sln add services/IdentityService/IdentityService.API/IdentityService.API.csproj
dotnet sln add services/ProjectService/ProjectService.API/ProjectService.API.csproj
dotnet sln add services/FileService/FileService.API/FileService.API.csproj
dotnet sln add services/CommunicationService/CommunicationService.API/CommunicationService.API.csproj
dotnet sln add services/CollaborationService/CollaborationService.API/CollaborationService.API.csproj
dotnet sln add services/RunnerService/RunnerService.API/RunnerService.API.csproj
dotnet sln add services/SubscriptionService/SubscriptionService.API/SubscriptionService.API.csproj
dotnet sln add services/NotificationService/NotificationService.API/NotificationService.API.csproj
dotnet sln add services/LogService/LogService.API/LogService.API.csproj

# Добавить Shared библиотеки (опционально, можно ссылаться через Shared.sln)
dotnet sln add shared/Shared.Core/Shared.Core.csproj
dotnet sln add shared/Shared.Contracts/Shared.Contracts.csproj
dotnet sln add shared/Shared.Infrastructure/Shared.Infrastructure.csproj

# Добавить Gateway
dotnet sln add gateway/Gateway.API/Gateway.API.csproj
```

**Примечание:** 
- Shared библиотеки имеют свой отдельный `Shared.sln` для независимой разработки
- В корневой `WebCode.Backend.sln` они добавлены для удобства, но можно работать только с `Shared.sln` при разработке shared компонентов

## Чеклист создания всех сервисов

- [ ] IdentityService (перемещен)
- [ ] ProjectService (перемещен)
- [ ] FileService (создать)
- [ ] CommunicationService (создать)
- [ ] CollaborationService (создать)
- [ ] RunnerService (создать)
- [ ] SubscriptionService (создать)
- [ ] NotificationService (создать)
- [ ] LogService (создать)
- [ ] Shared.Core (создать)
- [ ] Shared.Contracts (создать)
- [ ] Shared.Infrastructure (создать)
- [ ] Gateway.API (создать)
- [ ] Infrastructure/docker-compose.yml (создать)

