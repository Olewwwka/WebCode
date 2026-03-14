export interface ProjectInviteDto {
  id: string;
  projectId: string;
  inviterId: string;
  inviteeId: string | null;
  inviteeEmail: string;
  status: ProjectInviteStatus;
  sentAt: string;
  expiresAt: string;
  projectName?: string; 
  inviterName?: string; 
}

export enum ProjectInviteStatus {
  Invited = 1,
  Accepted = 2,
  Declined = 3
}

export interface InviteProjectRequest {
  inviteeId: string; 
}

export interface AcceptInviteRequest {
  token: string;
}

export interface NotificationDto {
  id: string;
  type: NotificationType;
  title: string;
  message: string;
  isRead: boolean;
  createdAt: string;
  data?: any; 
}

export enum NotificationType {
  FriendRequest = 'FriendRequest',
  FriendRequestAccepted = 'FriendRequestAccepted',
  ProjectInvite = 'ProjectInvite',
  ProjectInviteAccepted = 'ProjectInviteAccepted'
}

