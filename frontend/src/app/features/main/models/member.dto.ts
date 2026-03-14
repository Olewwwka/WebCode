export interface ProjectMemberDto {
  id: string;
  projectId: string;
  userId: string;
  role: ProjectMemberRole;
  permissions: number;
  joinedAt: string;
}

export type ProjectMemberRole = 'Admin' | 'Contributor' | 'Reader';

export interface AddMemberRequest {
  userId: string;
  role: ProjectMemberRole;
}

export interface UpdateMemberRoleRequest {
  newRole: ProjectMemberRole;
}

export enum ProjectMemberPermissions {
  None = 0,
  FullAccess = 1,
  Edit = 2,
  CreateFile = 4,
  AddMembers = 8
}

export function hasPermission(permissions: number, permission: ProjectMemberPermissions): boolean {
  return (permissions & permission) === permission;
}

export function getPermissionNames(permissions: number): string[] {
  const names: string[] = [];
  if (hasPermission(permissions, ProjectMemberPermissions.FullAccess)) {
    names.push('Полный доступ');
  }
  if (hasPermission(permissions, ProjectMemberPermissions.Edit)) {
    names.push('Редактирование');
  }
  if (hasPermission(permissions, ProjectMemberPermissions.CreateFile)) {
    names.push('Создание файлов');
  }
  if (hasPermission(permissions, ProjectMemberPermissions.AddMembers)) {
    names.push('Добавление участников');
  }
  return names;
}


