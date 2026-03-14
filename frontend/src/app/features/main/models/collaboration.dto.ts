export interface ParticipantDto {
  userId: string;
  name: string;
  avatarUrl: string;
  color: string;
}

export interface CursorDto {
  userId: string;
  fileId: string;
  line: number;
  column: number;
  endLine?: number | null;
  endColumn?: number | null;
}

export interface LineLockDto {
  userId: string;
  fileId: string;
  startLine: number;
  endLine: number;
}

export interface ChangeRecordDto {
  id: string;
  userId: string;
  userName?: string;
  fileId: string;
  timestamp: string;
  patch: string;
  previousContent?: string;
  startLine: number;
  endLine: number;
}

export interface FileLockDto {
  fileId: string;
  userId: string;
  userName: string;
  lockedAt: string;
}

export interface FileStateDto {
  fileId: string;
  participants: ParticipantDto[];
  cursors: CursorDto[];
  locks: LineLockDto[];
  history: ChangeRecordDto[];
  editLock?: FileLockDto | null;
}

