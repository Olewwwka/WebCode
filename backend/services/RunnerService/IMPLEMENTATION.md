# Реализация системы выполнения кода в Kubernetes

## Обзор

Система выполнения кода была полностью переработана согласно плану. Теперь используется следующая архитектура:

1. **Sandbox директории** на хосте (`/tmp/devcloud/sandbox/{jobId}`)
2. **Kubernetes Job** вместо Pod для более надежного управления жизненным циклом
3. **hostPath volume** для монтирования sandbox в контейнер
4. **Универсальный скрипт run.sh** для выполнения кода
5. **Docker образы** с предустановленными SDK/рантаймами

## Архитектура

### Поток выполнения

1. **Получение задания** (Worker)
   - `CreateExecutionJobCommandHandler` получает команду от фронта
   - Создается запись `ExecutionJob` в БД со статусом `Pending`

2. **Создание sandbox**
   - `SandboxService.CreateSandboxAsync()` создает директорию `/tmp/devcloud/sandbox/{jobId}`
   - Устанавливаются права доступа

3. **Загрузка файлов проекта**
   - `SandboxService.LoadProjectFilesAsync()` загружает все файлы из FileService
   - Восстанавливается структура папок проекта

4. **Подготовка метаданных**
   - Создается файл `.runner-meta` с информацией о языке, entry point, таймауте
   - Копируется скрипт `run.sh` в sandbox

5. **Создание Kubernetes Job**
   - `KubernetesService.CreateJobAsync()` создает Job с:
     - `backoffLimit: 0` (не перезапускать при ошибке)
     - `hostPath` volume для монтирования sandbox
     - Ресурсными лимитами (CPU, Memory)
     - Security context с минимальными привилегиями

6. **Стриминг логов**
   - `KubernetesService.StreamJobLogsAsync()` читает логи Pod'а в реальном времени
   - Логи отправляются клиенту через SignalR

7. **Мониторинг выполнения**
   - Проверяется статус Job каждую секунду
   - Обрабатываются таймауты и ошибки
   - Получается exit code контейнера

8. **Завершение и очистка**
   - Job удаляется через Kubernetes API
   - Sandbox очищается (если `PersistArtifacts = false`)
   - Статус обновляется в БД

## Компоненты

### SandboxService

Управляет sandbox директориями на хосте:

- `CreateSandboxAsync()` - создает директорию
- `LoadProjectFilesAsync()` - загружает файлы проекта
- `CreateRunnerMetaAsync()` - создает `.runner-meta` файл
- `CopyRunScriptAsync()` - копирует `run.sh`
- `CleanupSandboxAsync()` - удаляет директорию

### KubernetesService

Работает с Kubernetes API:

- `CreateJobAsync()` - создает Job с hostPath volume
- `StreamJobLogsAsync()` - стримит логи в реальном времени
- `GetJobStatusAsync()` - получает статус Job
- `GetJobExitCodeAsync()` - получает exit code контейнера
- `DeleteJobAsync()` - удаляет Job и Pod'ы

### run.sh

Универсальный скрипт выполнения:

1. Читает `.runner-meta` или определяет язык по файлам
2. Устанавливает зависимости (dotnet restore, npm install, pip install и т.д.)
3. Собирает проект при необходимости
4. Запускает код с таймаутом
5. Возвращает корректный exit code

## Docker образы

Каждый язык имеет свой Dockerfile:

- `docker-images/dotnet/Dockerfile` - .NET SDK 7.0
- `docker-images/node/Dockerfile` - Node.js 20
- `docker-images/python/Dockerfile` - Python 3.11
- `docker-images/java/Dockerfile` - OpenJDK 17 + Maven

Все образы включают:
- `bash`, `coreutils`, `jq`, `timeout`
- Скрипт `run.sh` в `/workspace/run.sh`

## Конфигурация

### appsettings.json

```json
{
  "Kubernetes": {
    "ImageRegistry": {
      "nodejs": "devcloud-node:latest",
      "python": "devcloud-python:latest",
      "csharp": "devcloud-dotnet:latest",
      "java": "devcloud-java:latest"
    }
  },
  "Sandbox": {
    "BasePath": "/tmp/devcloud/sandbox",
    "PersistArtifacts": false,
    "CleanupIntervalMinutes": 60
  }
}
```

## Безопасность

- Контейнеры запускаются с минимальными привилегиями
- `AllowPrivilegeEscalation: false`
- Все capabilities удалены (`Drop: ALL`)
- Сеть может быть отключена через NetworkPolicy (не реализовано в текущей версии)

## Ограничения

- Сеть внутри контейнера не отключена (можно добавить через NetworkPolicy)
- Кэширование зависимостей работает только внутри одного Job (EmptyDir)
- Для продакшена рекомендуется использовать PersistentVolume для кэша

## Следующие шаги

1. Собрать Docker образы и опубликовать в registry
2. Обновить `appsettings.json` с путями к образам
3. Протестировать на простых проектах
4. Добавить NetworkPolicy для отключения сети (опционально)
5. Настроить PersistentVolume для кэша зависимостей (опционально)

