export interface ProjectHistoryDto {
  id: string;
  projectId: string;
  actorId: string;
  action: ProjectActions;
  details?: string;
  createdAt: string;
}

export enum ProjectActions {
  CreatedProject = 1,
  UpdatedProject = 2,
  DeletedProject = 3,
  AddedToProject = 23,
  RemovedFromProject = 24,
  ChangedParticipantRole = 25,
  InvitedToProject = 26,
  AcceptedInvitation = 27,
  DeclinedInvitation = 28
}

export function getActionName(action: ProjectActions): string {
  const actionNames: { [key in ProjectActions]?: string } = {
    [ProjectActions.CreatedProject]: 'Создан проект',
    [ProjectActions.UpdatedProject]: 'Обновлен проект',
    [ProjectActions.DeletedProject]: 'Удален проект',
    [ProjectActions.AddedToProject]: 'Добавлен участник',
    [ProjectActions.RemovedFromProject]: 'Удален участник',
    [ProjectActions.ChangedParticipantRole]: 'Изменена роль участника',
    [ProjectActions.InvitedToProject]: 'Отправлено приглашение',
    [ProjectActions.AcceptedInvitation]: 'Принято приглашение',
    [ProjectActions.DeclinedInvitation]: 'Отклонено приглашение'
  };
  return actionNames[action] || `Действие ${action}`;
}


