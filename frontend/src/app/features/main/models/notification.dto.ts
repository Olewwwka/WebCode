export enum NotificationStatus {
  Unread = 0,
  Read = 1
}

export interface NotificationDto {
  id: string;
  userId: string;
  type: string;
  title: string;
  body: string;
  entityType?: string;
  entityId?: string;
  metadata?: string;
  status: NotificationStatus;
  createdAt: string;
  readAt?: string;
  eventId: string;
}

export interface UnreadCountResponse {
  count: number;
}
