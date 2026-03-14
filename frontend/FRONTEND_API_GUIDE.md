# ProjectService API - Руководство для фронтенда

## Базовый URL
```
http://localhost:{port}/api/v1
```

## Аутентификация
Все эндпоинты требуют JWT токен в заголовке:
```
Authorization: Bearer {token}
```

---

## 📋 API Endpoints

### 1. Projects (Проекты)

#### 1.1 Создать проект
**POST** `/api/v1/projects`

**Request Body:**
```json
{
  "name": "My Project",
  "description": "Project description",
  "language": 1,  // ProjectLanguage: CSharp=1, NodeJS=2, CPlus=3, Java=4
  "isPublic": false
}
```

**Response:** `201 Created`
```json
{
  "id": "guid",
  "ownerId": "guid",
  "name": "My Project",
  "description": "Project description",
  "language": 1,
  "isPublic": false,
  "createdAt": "2025-01-01T00:00:00Z",
  "updatedAt": "2025-01-01T00:00:00Z"
}
```

**Location Header:** `/api/v1/projects/{projectId}`

---

#### 1.2 Получить список проектов
**GET** `/api/v1/projects`

**Query Parameters:**
- `ownerId?` (Guid) - фильтр по владельцу
- `memberId?` (Guid) - фильтр по участнику
- `search?` (string) - поиск по названию
- `isPublic?` (bool) - фильтр по публичности
- `page` (int, default: 1) - номер страницы
- `size` (int, default: 20) - размер страницы

**Response:** `200 OK`
```json
{
  "items": [
    {
      "id": "guid",
      "ownerId": "guid",
      "name": "My Project",
      "description": "Project description",
      "language": 1,
      "isPublic": false,
      "createdAt": "2025-01-01T00:00:00Z",
      "updatedAt": "2025-01-01T00:00:00Z"
    }
  ],
  "totalCount": 100,
  "page": 1,
  "pageSize": 20,
  "totalPages": 5,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

---

#### 1.3 Получить проект по ID
**GET** `/api/v1/projects/{projectId}`

**Response:** `200 OK` (ProjectDto) или `404 Not Found`

---

#### 1.4 Обновить проект
**PATCH** `/api/v1/projects/{projectId}`

**Request Body (все поля опциональны):**
```json
{
  "name": "Updated Name",
  "description": "Updated description",
  "language": 2,
  "isPublic": true
}
```

**Response:** `200 OK` (ProjectDto)

---

#### 1.5 Удалить проект
**DELETE** `/api/v1/projects/{projectId}`

**Response:** `204 No Content`

---

### 2. Project Members (Участники проекта)

#### 2.1 Добавить участника
**POST** `/api/v1/projects/{projectId}/members`

**Request Body:**
```json
{
  "userId": "guid",
  "role": "Contributor"  // "Admin", "Contributor", "Reader"
}
```

**Response:** `201 Created` (ProjectMemberDto)
```json
{
  "id": "guid",
  "projectId": "guid",
  "userId": "guid",
  "role": "Contributor",
  "permissions": 6,  // ProjectMemberPermissions (Flags enum)
  "joinedAt": "2025-01-01T00:00:00Z"
}
```

---

#### 2.2 Получить список участников
**GET** `/api/v1/projects/{projectId}/members`

**Response:** `200 OK`
```json
[
  {
    "id": "guid",
    "projectId": "guid",
    "userId": "guid",
    "role": "Admin",
    "permissions": 15,
    "joinedAt": "2025-01-01T00:00:00Z"
  }
]
```

---

#### 2.3 Удалить участника
**DELETE** `/api/v1/projects/{projectId}/members/{userId}`

**Response:** `204 No Content`

---

#### 2.4 Изменить роль участника
**PATCH** `/api/v1/projects/{projectId}/members/{userId}/role`

**Request Body:**
```json
{
  "newRole": "Admin"  // "Admin", "Contributor", "Reader"
}
```

**Response:** `200 OK` (ProjectMemberDto)

---

### 3. Project History (История проекта)

#### 3.1 Получить историю проекта
**GET** `/api/v1/projects/{projectId}/history`

**Query Parameters:**
- `limit` (int, default: 50, max: 100) - количество записей

**Response:** `200 OK`
```json
[
  {
    "id": "guid",
    "projectId": "guid",
    "actorId": "guid",
    "action": 1,  // ProjectActions enum
    "details": "{\"Name\":\"My Project\"}",  // JSON string
    "createdAt": "2025-01-01T00:00:00Z"
  }
]
```

**ProjectActions:**
- `1` - CreatedProject
- `2` - UpdatedProject
- `3` - DeletedProject
- `23` - AddedToProject
- `24` - RemovedFromProject
- `25` - ChangedParticipantRole
- и другие...

---

### 4. Project Invites (Приглашения)

#### 4.1 Пригласить участника
**POST** `/api/v1/projects/{projectId}/invites`

**Request Body:**
```json
{
  "inviteeEmail": "user@example.com"
}
```

**Response:** `201 Created` (ProjectInviteDto)
```json
{
  "id": "guid",
  "projectId": "guid",
  "inviterId": "guid",
  "inviteeId": null,
  "inviteeEmail": "user@example.com",
  "status": 1,  // ProjectInviteStatus: Invited=1, Accepted=2, Declined=3
  "sentAt": "2025-01-01T00:00:00Z",
  "expiresAt": "2025-01-08T00:00:00Z"
}
```

---

#### 4.2 Принять приглашение
**POST** `/api/v1/projects/invites/accept`

**Request Body:**
```json
{
  "token": "invite-token-from-email"
}
```

**Response:** `200 OK` (ProjectMemberDto)

---

## 🔔 SignalR Events

### Подключение к Hub
```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("http://localhost:{port}/hubs/project", {
        accessTokenFactory: () => getJwtToken()
    })
    .withAutomaticReconnect()
    .build();

await connection.start();
```

### Методы Hub

#### JoinProject
```javascript
await connection.invoke("JoinProject", projectId);
```

#### LeaveProject
```javascript
await connection.invoke("LeaveProject", projectId);
```

### События от сервера

#### ProjectUpdated
```javascript
connection.on("ProjectUpdated", (event) => {
    // event: ProjectUpdatedEvent
    console.log("Project updated:", event);
});
```

#### MemberAdded
```javascript
connection.on("MemberAdded", (event) => {
    // event: ProjectMemberAddedEvent
    console.log("Member added:", event);
});
```

#### MemberRemoved
```javascript
connection.on("MemberRemoved", (event) => {
    // event: ProjectMemberRemovedEvent
    console.log("Member removed:", event);
});
```

#### UserJoinedProject
```javascript
connection.on("UserJoinedProject", (data) => {
    // data: { projectId, userId }
    console.log("User joined project:", data);
});
```

#### UserLeftProject
```javascript
connection.on("UserLeftProject", (data) => {
    // data: { projectId, userId }
    console.log("User left project:", data);
});
```

---

## 📦 Типы данных

### ProjectLanguage (enum)
- `1` - CSharp
- `2` - NodeJS
- `3` - CPlus
- `4` - Java

### ProjectMemberPermissions (Flags enum)
- `0` - None
- `1` - FullAccess
- `2` - Edit
- `4` - CreateFile
- `8` - AddMembers

### ProjectInviteStatus (enum)
- `1` - Invited
- `2` - Accepted
- `3` - Declined

### ProjectActions (enum)
См. полный список в коде выше.

---

## 🎨 Что нужно на фронтенде

### 1. Страницы/Компоненты

#### Проекты
- ✅ **Список проектов** (`/projects`)
  - Фильтры: мои проекты, проекты где я участник, публичные проекты
  - Поиск по названию
  - Пагинация
  - Карточки проектов с основной информацией

- ✅ **Создание проекта** (`/projects/new`)
  - Форма: название, описание, язык, публичность
  - Валидация

- ✅ **Детали проекта** (`/projects/{id}`)
  - Информация о проекте
  - Кнопки: редактировать, удалить (только owner)
  - Список участников
  - История проекта

- ✅ **Редактирование проекта** (`/projects/{id}/edit`)
  - Форма с текущими значениями
  - Частичное обновление (только измененные поля)

#### Участники
- ✅ **Управление участниками** (`/projects/{id}/members`)
  - Список участников с ролями
  - Добавление участника (по userId или email)
  - Изменение роли
  - Удаление участника
  - Отображение прав доступа

#### Приглашения
- ✅ **Приглашения** (`/projects/{id}/invites`)
  - Список отправленных приглашений
  - Отправка нового приглашения (по email)
  - Статус приглашений (Invited, Accepted, Declined)
  - Ссылка для принятия приглашения

- ✅ **Принятие приглашения** (`/invites/accept?token=...`)
  - Страница для принятия приглашения по токену
  - Отображение информации о проекте
  - Кнопка "Принять"

#### История
- ✅ **История проекта** (`/projects/{id}/history`)
  - Список событий с временными метками
  - Фильтрация по типу действия
  - Отображение деталей (JSON парсинг)

### 2. Сервисы/API клиенты

#### ProjectService
```typescript
class ProjectService {
  // Projects
  createProject(data: CreateProjectRequest): Promise<ProjectDto>
  getProjects(filters: GetProjectsFilters): Promise<PagedResultDto<ProjectDto>>
  getProjectById(id: Guid): Promise<ProjectDto>
  updateProject(id: Guid, data: UpdateProjectRequest): Promise<ProjectDto>
  deleteProject(id: Guid): Promise<void>
  
  // Members
  addMember(projectId: Guid, userId: Guid, role: string): Promise<ProjectMemberDto>
  getMembers(projectId: Guid): Promise<ProjectMemberDto[]>
  removeMember(projectId: Guid, userId: Guid): Promise<void>
  updateMemberRole(projectId: Guid, userId: Guid, newRole: string): Promise<ProjectMemberDto>
  
  // History
  getHistory(projectId: Guid, limit?: number): Promise<ProjectHistoryDto[]>
  
  // Invites
  inviteMember(projectId: Guid, email: string): Promise<ProjectInviteDto>
  acceptInvite(token: string): Promise<ProjectMemberDto>
}
```

#### SignalRService
```typescript
class ProjectSignalRService {
  connect(): Promise<void>
  disconnect(): Promise<void>
  joinProject(projectId: Guid): Promise<void>
  leaveProject(projectId: Guid): Promise<void>
  
  // Event handlers
  onProjectUpdated(callback: (event: ProjectUpdatedEvent) => void): void
  onMemberAdded(callback: (event: ProjectMemberAddedEvent) => void): void
  onMemberRemoved(callback: (event: ProjectMemberRemovedEvent) => void)
  onUserJoined(callback: (data: { projectId, userId }) => void): void
  onUserLeft(callback: (data: { projectId, userId }) => void): void
}
```

### 3. Типы/Интерфейсы

```typescript
interface ProjectDto {
  id: string;
  ownerId: string;
  name: string;
  description?: string;
  language: ProjectLanguage;
  isPublic: boolean;
  createdAt: string;
  updatedAt: string;
}

interface ProjectMemberDto {
  id: string;
  projectId: string;
  userId: string;
  role: string;
  permissions: number;
  joinedAt: string;
}

interface ProjectHistoryDto {
  id: string;
  projectId: string;
  actorId: string;
  action: ProjectActions;
  details?: string;
  createdAt: string;
}

interface ProjectInviteDto {
  id: string;
  projectId: string;
  inviterId: string;
  inviteeId?: string;
  inviteeEmail: string;
  status: ProjectInviteStatus;
  sentAt: string;
  expiresAt: string;
}

interface PagedResultDto<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

enum ProjectLanguage {
  CSharp = 1,
  NodeJS = 2,
  CPlus = 3,
  Java = 4
}

enum ProjectInviteStatus {
  Invited = 1,
  Accepted = 2,
  Declined = 3
}

enum ProjectActions {
  CreatedProject = 1,
  UpdatedProject = 2,
  DeletedProject = 3,
  // ... и другие
}
```

### 4. Обработка ошибок

```typescript
// ErrorResponse структура
interface ErrorResponse {
  error: string;
  code?: string;
  message: string;
  details?: any;
}

// HTTP статусы
// 400 - InvalidProjectOperationException
// 403 - ProjectAccessDeniedException
// 404 - ProjectNotFoundException, ProjectMemberNotFoundException
// 422 - ValidationException
// 500 - InternalServerError
```

### 5. Особенности реализации

#### Авторизация
- Все запросы требуют JWT токен
- Проверка прав доступа на фронте (опционально, для UX)
- Реальная проверка на бэкенде

#### Real-time обновления
- Подключение к SignalR Hub при открытии проекта
- Автоматическое обновление UI при событиях
- Отключение при закрытии проекта

#### Кэширование
- Кэширование списка проектов (2 минуты)
- Кэширование деталей проекта (5 минут)
- Инвалидация при изменениях

#### Пагинация
- Бесконечная прокрутка или кнопки "Следующая/Предыдущая"
- Сохранение состояния фильтров в URL

---

## 📝 Примеры использования

### Создание проекта
```typescript
const project = await projectService.createProject({
  name: "My New Project",
  description: "Description",
  language: ProjectLanguage.CSharp,
  isPublic: false
});
```

### Получение проектов с фильтрами
```typescript
const projects = await projectService.getProjects({
  ownerId: currentUserId,
  page: 1,
  size: 20
});
```

### Подключение к SignalR
```typescript
await signalRService.connect();
await signalRService.joinProject(projectId);

signalRService.onProjectUpdated((event) => {
  // Обновить UI
  updateProjectInStore(event);
});
```

---

## ✅ Чеклист для фронтенда

- [ ] API клиент для всех эндпоинтов
- [ ] Типы/интерфейсы для всех DTO
- [ ] Обработка ошибок (400, 403, 404, 422, 500)
- [ ] Страница списка проектов с фильтрами
- [ ] Страница создания проекта
- [ ] Страница деталей проекта
- [ ] Страница редактирования проекта
- [ ] Управление участниками
- [ ] Управление приглашениями
- [ ] Страница принятия приглашения
- [ ] История проекта
- [ ] SignalR подключение и обработка событий
- [ ] Пагинация
- [ ] Валидация форм
- [ ] Loading states
- [ ] Error states
- [ ] Empty states

