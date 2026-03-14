import { Injectable, OnDestroy } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { ChangeRecordDto, CursorDto, FileStateDto, LineLockDto, ParticipantDto } from '../models/collaboration.dto';

@Injectable({
  providedIn: 'root'
})
export class CollaborationSignalRService implements OnDestroy {
  private hubConnection?: HubConnection;
  private readonly API_URL = 'http://localhost:5000';
  private readonly ACCESS_TOKEN_KEY = 'access_token';
  private currentProjectId?: string;
  private currentFileId?: string;
  private participant?: ParticipantDto;

  presenceChanged$ = new Subject<{ projectId: string; participants: ParticipantDto[] }>();
  filePresenceUpdated$ = new Subject<{ fileId: string; participants: ParticipantDto[] }>();
  fileState$ = new Subject<FileStateDto>();
  cursorUpdated$ = new Subject<CursorDto>();
  linesLocked$ = new Subject<LineLockDto>();
  linesUnlocked$ = new Subject<{ fileId: string; userId: string; startLine: number; endLine: number }>();
  changeApplied$ = new Subject<ChangeRecordDto>();
  lockRejected$ = new Subject<LineLockDto>();
  fileLockAcquired$ = new Subject<{ fileId: string; userId: string; userName: string; lockedAt: string }>();
  fileLockReleased$ = new Subject<{ fileId: string; userId: string }>();
  fileLockRejected$ = new Subject<{ fileId: string; lockedBy: { userId: string; userName: string } }>();
  editBlocked$ = new Subject<{ fileId: string; message: string }>();
  fileSaved$ = new Subject<{ fileId: string; timestamp: string }>();

  async connect(projectId: string, participant: ParticipantDto): Promise<void> {
    this.participant = participant;
    const token = localStorage.getItem(this.ACCESS_TOKEN_KEY);
    if (!token) {
      console.warn('No token found, cannot connect to SignalR');
      return;
    }

    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      return;
    }

    this.hubConnection = new HubConnectionBuilder()
      .withUrl(`${this.API_URL}/hubs/collaboration`, {
        accessTokenFactory: () => token,
        withCredentials: true
      })
      .withAutomaticReconnect()
      .build();

    this.registerHandlers();
    this.registerReconnect();

    try {
      await this.hubConnection.start();
      this.currentProjectId = projectId;
      await this.joinProject(projectId, participant);
      console.log('Collaboration SignalR connected');
    } catch (error) {
      console.error('Error establishing collaboration SignalR connection:', error);
    }
  }

  private registerHandlers(): void {
    if (!this.hubConnection) return;

    this.hubConnection.on('PresenceChanged', (payload: { projectId: string; participants: ParticipantDto[] }) => {
      this.presenceChanged$.next(payload);
    });

    this.hubConnection.on('FilePresenceUpdated', (payload: { fileId: string; participants: ParticipantDto[] }) => {
      console.debug('[collab] FilePresenceUpdated', payload);
      this.filePresenceUpdated$.next(payload);
    });

    this.hubConnection.on('FileState', (state: FileStateDto) => {
      console.debug('[collab] FileState', state);
      this.fileState$.next(state);
    });

    this.hubConnection.on('CursorUpdated', (cursor: CursorDto) => {
      this.cursorUpdated$.next(cursor);
    });

    this.hubConnection.on('LinesLocked', (lock: LineLockDto) => {
      this.linesLocked$.next(lock);
    });

    this.hubConnection.on('LinesUnlocked', (data: { fileId: string; userId: string; startLine: number; endLine: number }) => {
      this.linesUnlocked$.next(data);
    });

    this.hubConnection.on('ChangeApplied', (change: ChangeRecordDto) => {
      console.debug('[collab] ChangeApplied', change);
      this.changeApplied$.next(change);
    });

    this.hubConnection.on('LockRejected', (lock: LineLockDto) => {
      this.lockRejected$.next(lock);
    });

    this.hubConnection.on('FileLockAcquired', (data: { fileId: string; userId: string; userName: string; lockedAt: string }) => {
      this.fileLockAcquired$.next(data);
    });

    this.hubConnection.on('FileLockReleased', (data: { fileId: string; userId: string }) => {
      this.fileLockReleased$.next(data);
    });

    this.hubConnection.on('FileLockRejected', (data: { fileId: string; lockedBy: { userId: string; userName: string } }) => {
      this.fileLockRejected$.next(data);
    });

    this.hubConnection.on('EditBlocked', (data: { fileId: string; message: string }) => {
      this.editBlocked$.next(data);
    });

    this.hubConnection.on('FileSaved', (data: { fileId: string; timestamp: string }) => {
      this.fileSaved$.next(data);
    });
  }

  async disconnect(): Promise<void> {
    if (this.hubConnection && this.hubConnection.state !== HubConnectionState.Disconnected) {
      await this.hubConnection.stop();
      this.currentProjectId = undefined;
      this.currentFileId = undefined;
      console.log('Collaboration SignalR disconnected');
    }
  }

  async joinProject(projectId: string, participant: ParticipantDto): Promise<void> {
    if (!this.hubConnection || this.hubConnection.state !== HubConnectionState.Connected) {
      await this.connect(projectId, participant);
    }

    if (this.hubConnection) {
      await this.hubConnection.invoke('JoinProject', projectId, participant);
    }
  }

  async leaveProject(projectId: string): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      await this.hubConnection.invoke('LeaveProject', projectId);
    }
  }

  async openFile(projectId: string, fileId: string, participant: ParticipantDto): Promise<void> {
    if (!this.hubConnection || this.hubConnection.state !== HubConnectionState.Connected) {
      await this.connect(projectId, participant);
    }
    this.currentProjectId = projectId;
    this.currentFileId = fileId;
    if (this.hubConnection) {
      await this.hubConnection.invoke('OpenFile', projectId, fileId, participant);
    }
  }

  async closeFile(projectId: string, fileId: string): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      await this.hubConnection.invoke('CloseFile', projectId, fileId);
    }
  }

  async sendCursor(projectId: string, fileId: string, cursor: CursorDto): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      await this.hubConnection.invoke('UpdateCursor', projectId, fileId, cursor);
    }
  }

  async lockLines(projectId: string, fileId: string, lock: LineLockDto): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      await this.hubConnection.invoke('LockLines', projectId, fileId, lock);
    }
  }

  async unlockLines(projectId: string, fileId: string, startLine: number, endLine: number): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      await this.hubConnection.invoke('UnlockLines', projectId, fileId, startLine, endLine);
    }
  }

  async sendChange(projectId: string, fileId: string, change: { patch: string; previousContent?: string; startLine: number; endLine: number }): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      await this.hubConnection.invoke('SendChange', projectId, fileId, change.patch, change.previousContent ?? null, change.startLine, change.endLine);
    }
  }

  async acquireEditLock(projectId: string, fileId: string): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      await this.hubConnection.invoke('AcquireEditLock', projectId, fileId);
    }
  }

  async releaseEditLock(projectId: string, fileId: string): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      await this.hubConnection.invoke('ReleaseEditLock', projectId, fileId);
    }
  }

  async saveFile(projectId: string, fileId: string, content: string, previousContent?: string): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      await this.hubConnection.invoke('SaveFile', projectId, fileId, content, previousContent ?? null);
    }
  }

  isConnected(): boolean {
    return !!this.hubConnection && this.hubConnection.state === HubConnectionState.Connected;
  }

  ngOnDestroy(): void {
    this.disconnect();
  }

  private registerReconnect(): void {
    if (!this.hubConnection) return;
    this.hubConnection.onreconnected(async () => {
      if (this.currentProjectId && this.participant) {
        await this.joinProject(this.currentProjectId, this.participant);
        if (this.currentFileId) {
          await this.openFile(this.currentProjectId, this.currentFileId, this.participant);
        }
      }
    });
  }
}

