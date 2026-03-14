# RunnerService - Микросервис для запуска кода

## 📋 Обзор

**RunnerService** - микросервис для выполнения кода в изолированных Kubernetes Pod'ах. Поддерживает управление ресурсами, безопасность и мониторинг выполнения.

## 🏗️ Структура проекта

```
RunnerService/
├── RunnerService.API/              # Web API слой
│   ├── Controllers/                # REST API контроллеры
│   ├── Extensions/                 # Extension методы для DI
│   └── Program.cs                  # Точка входа
├── RunnerService.Application/      # Application слой (UseCases, DTOs)
│   ├── DTO/                        # Data Transfer Objects
│   ├── UseCases/                   # Commands и Queries
│   └── Mappers/                    # AutoMapper профили
├── RunnerService.Core/             # Core слой (Entities, Abstractions)
│   ├── Entities/                   # Domain entities
│   ├── Enums/                      # Перечисления
│   ├── Abstractions/               # Интерфейсы
│   └── Exceptions/                 # Исключения
└── RunnerService.Infrastructure/   # Infrastructure слой
    ├── Services/                   # Реализации сервисов
    ├── Repositories/              # Репозитории
    └── Data/                      # DbContext
```

## ✨ Реализованные функции

### ✅ Управление ресурсами
- **CPU лимиты**: Настраиваемые лимиты CPU (например, "500m", "1", "2")
- **Память**: Настраиваемые лимиты памяти (например, "512Mi", "1Gi", "2Gi")
- **Таймауты**: Автоматическое завершение при превышении времени выполнения
- **Resource Requests**: Минимальные требования к ресурсам

### ✅ Безопасность
- **ReadOnlyRootFilesystem**: Файловая система только для чтения
- **RunAsNonRoot**: Запуск от непривилегированного пользователя
- **Capabilities Drop**: Удаление всех capabilities (ALL)
- **AllowPrivilegeEscalation**: Запрет повышения привилегий

### ✅ Поддерживаемые языки
- **Node.js** (JavaScript/TypeScript)
- **Python**
- **C#** (.NET)
- **Java**
- **C++**
- **Go**
- **Rust**

### ✅ Мониторинг и логирование
- Автоматический мониторинг статуса pod'ов
- Получение логов выполнения
- Отслеживание времени выполнения
- Обработка ошибок и таймаутов

## 🔧 Конфигурация

### appsettings.json

```json
{
  "Kubernetes": {
    "ConfigPath": "",  // Путь к kubeconfig (пусто для in-cluster)
    "DefaultNamespace": "default",
    "DefaultResourceLimits": {
      "Cpu": "500m",
      "Memory": "512Mi",
      "TimeoutSeconds": 30,
      "ReadOnlyRootFilesystem": true,
      "RunAsNonRoot": true
    }
  }
}
```

## 📡 API Endpoints

### POST `/api/v1/projects/{projectId}/executions`
Создание задачи на выполнение кода.

**Request Body:**
```json
{
  "language": "NodeJs",
  "code": "console.log('Hello, World!');",
  "input": null,
  "filePath": null,
  "timeoutSeconds": 30,
  "resourceLimits": {
    "cpu": "500m",
    "memory": "512Mi",
    "timeoutSeconds": 30
  }
}
```

**Response:**
```json
{
  "id": "guid",
  "projectId": "guid",
  "userId": "guid",
  "language": "NodeJs",
  "status": "Running",
  "createdAt": "2025-12-08T01:00:00Z",
  "startedAt": "2025-12-08T01:00:01Z"
}
```

### GET `/api/v1/projects/{projectId}/executions/{jobId}`
Получение статуса и результатов выполнения.

**Response:**
```json
{
  "id": "guid",
  "status": "Completed",
  "output": "Hello, World!\n",
  "error": null,
  "exitCode": 0,
  "executionTime": "00:00:01.234",
  "completedAt": "2025-12-08T01:00:02Z"
}
```

## 🚀 Что нужно сделать дальше

### 1. Интеграция с RabbitMQ (Очередь задач)
- Создать очередь для асинхронного выполнения
- Worker процессы для обработки задач
- Приоритизация задач

### 2. Интеграция с FileService
- Получение файлов проекта для выполнения
- Поддержка многофайловых проектов
- Копирование зависимостей (package.json, requirements.txt и т.д.)

### 3. Улучшенная поддержка stdin
- Передача stdin в pod
- Интерактивные программы

### 4. Расширенная безопасность
- Network policies
- Pod Security Policies
- Seccomp profiles

### 5. Мониторинг ресурсов
- Метрики использования CPU/памяти
- Алерты при превышении лимитов
- История выполнения

## 📦 Зависимости

- **Kubernetes Client** (KubernetesClient 13.0.0)
- **PostgreSQL** (для хранения метаданных задач)
- **RabbitMQ** (для очереди задач - в планах)
- **FileService** (для получения файлов проекта - в планах)

## 🔐 Безопасность

Все pod'ы запускаются с:
- `ReadOnlyRootFilesystem: true`
- `RunAsNonRoot: true`
- `AllowPrivilegeEscalation: false`
- `Capabilities.Drop: ["ALL"]`

## 📝 Примеры использования

### Node.js
```javascript
console.log('Hello from Node.js!');
```

### Python
```python
print("Hello from Python!")
```

### C#
```csharp
Console.WriteLine("Hello from C#!");
```

## 🐛 Известные ограничения

1. **Однопоточное выполнение**: Каждая задача выполняется в отдельном pod
2. **Нет поддержки stdin**: Пока не реализовано
3. **Кэширование зависимостей**: 
   - ✅ Реализовано кэширование внутри pod'а через EmptyDir volumes
   - ⚠️ Кэш между pod'ами не работает (каждый pod создает новый EmptyDir)
   - 💡 Для продакшена рекомендуется использовать PersistentVolume для кэша между pod'ами
4. **Ограниченная поддержка зависимостей**: Полная интеграция с FileService реализована

