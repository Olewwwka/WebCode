# Статус реализации API на фронтенде

## ✅ Реализовано

### 1. Projects API
- ✅ `POST /api/v1/projects` - Создание проекта
- ✅ `GET /api/v1/projects` - Получение списка проектов (с фильтрами)
- ✅ `GET /api/v1/projects/{id}` - Получение проекта по ID
- ✅ `PATCH /api/v1/projects/{id}` - Обновление проекта
- ✅ `DELETE /api/v1/projects/{id}` - Удаление проекта

### 2. Members API
- ✅ `GET /api/v1/projects/{projectId}/members` - Получение списка участников
- ✅ `POST /api/v1/projects/{projectId}/members` - Добавление участника
- ✅ `DELETE /api/v1/projects/{projectId}/members/{userId}` - Удаление участника
- ✅ `PATCH /api/v1/projects/{projectId}/members/{userId}/role` - Изменение роли

### 3. Invites API
- ✅ `POST /api/v1/projects/{projectId}/invites` - Приглашение участника
- ✅ `POST /api/v1/projects/invites/accept` - Принятие приглашения
- ✅ `GET /api/v1/projects/invites/incoming` - Получение входящих приглашений
- ✅ `GET /api/v1/projects/invites/outgoing` - Получение исходящих приглашений
- ✅ `POST /api/v1/projects/invites/{inviteId}/decline` - Отклонение приглашения
- ✅ `DELETE /api/v1/projects/invites/{inviteId}` - Отмена приглашения

---

## ✅ Дополнительно реализовано

### 1. History API
- ✅ `GET /api/v1/projects/{projectId}/history` - Получение истории проекта
- ✅ Добавлен метод в `ProjectService`
- ✅ Создан DTO для истории (`history.dto.ts`)
- ✅ Добавлен компонент отображения истории на странице проекта

### 2. SignalR
- ✅ Подключение к SignalR Hub (`ProjectSignalRService`)
- ✅ Методы: `JoinProject`, `LeaveProject`
- ✅ Обработчики событий:
  - `ProjectUpdated` - обновление проекта
  - `MemberAdded` - добавление участника
  - `MemberRemoved` - удаление участника
  - `MemberRoleChanged` - изменение роли участника
  - `UserJoinedProject` - пользователь присоединился
  - `UserLeftProject` - пользователь покинул проект

### 3. Дополнительные функции для Invites
- ✅ UI для отправки приглашения по email (форма на странице проекта)
- ✅ Страница принятия приглашения по токену (`/invites/accept?token=...`)
- ✅ Отображение списка отправленных приглашений на странице проекта

---

## ✅ Всё реализовано!

Все функции из списка задач успешно реализованы:
1. ✅ **History API** - метод добавлен в ProjectService, история отображается на странице проекта
2. ✅ **Invites API в бэкенде** - все эндпоинты реализованы
3. ✅ **SignalR интеграция** - сервис создан, подключение и обработчики событий работают
4. ✅ **UI для приглашений по email** - форма добавлена на странице проекта
5. ✅ **Страница принятия приглашения** - компонент создан, маршрут добавлен
6. ✅ **Отображение исходящих приглашений** - список показывается на странице проекта

### Возможные улучшения (опционально)
- Улучшение уведомлений - более детальная информация, группировка
- Оптимизация SignalR - переподключение при потере соединения
- Кэширование истории проекта

---

## 📝 Замечания

1. ✅ Все эндпоинты для приглашений реализованы в бэкенде.

2. ✅ **GetIncomingInvitesAsync** - теперь поддерживает приглашения по email:
   - Получает email пользователя из JWT токена (claim `EmailAddress` или `email`)
   - Ищет приглашения где `inviteeEmail` совпадает с email пользователя и `inviteeId == null`
   - Объединяет результаты: приглашения по `inviteeId` И приглашения по `inviteeEmail`

