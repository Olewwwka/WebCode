export interface ChatParticipantDto {
  userId: string;
  isOnline: boolean;
  lastSeenAt?: string | null;
  avatarUrl?: string;
  displayName?: string;
}

export interface ChatMessageDto {
  id: string;
  senderId: string;
  content: string;
  createdAt: string;
}

export interface ChatSummaryDto {
  id: string;
  type: 'project' | 'direct';
  projectId?: string | null;
  participants: ChatParticipantDto[];
  lastMessage?: ChatMessageDto | null;
}

export interface ChatDetailsDto {
  id: string;
  type: 'project' | 'direct';
  projectId?: string | null;
  participants: ChatParticipantDto[];
  messages: ChatMessageDto[];
}

export interface SendMessageRequest {
  content: string;
}

export interface DirectChatRequest {
  targetUserId: string;
}
