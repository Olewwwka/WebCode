import { Injectable, OnDestroy } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { Subject } from 'rxjs';

export interface ProjectUpdatedEvent {
  projectId: string;
}

export interface ProjectMemberAddedEvent {
  projectId: string;
  userId: string;
  memberId: string;
}

export interface ProjectMemberRemovedEvent {
  projectId: string;
  userId: string;
}

export interface ProjectMemberRoleChangedEvent {
  projectId: string;
  userId: string;
  newRole: string;
}

export interface InviteStatusChangedEvent {
  inviteId: string;
  status: number;
  projectId: string;
}

@Injectable({
  providedIn: 'root'
})
export class ProjectSignalRService implements OnDestroy {
  private hubConnection?: HubConnection;
  private readonly API_URL = 'http://localhost:5000';
  private readonly ACCESS_TOKEN_KEY = 'access_token';


  projectUpdated$ = new Subject<ProjectUpdatedEvent>();
  memberAdded$ = new Subject<ProjectMemberAddedEvent>();
  memberRemoved$ = new Subject<ProjectMemberRemovedEvent>();
  memberRoleChanged$ = new Subject<ProjectMemberRoleChangedEvent>();
  inviteStatusChanged$ = new Subject<InviteStatusChangedEvent>();

  async connect(): Promise<void> {
    const token = localStorage.getItem(this.ACCESS_TOKEN_KEY);

    if (!token) {
      console.warn('No token found, cannot connect to SignalR');
      return;
    }

    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      return;
    }

    this.hubConnection = new HubConnectionBuilder()
      .withUrl(`${this.API_URL}/hubs/project`, {
        accessTokenFactory: () => token,
        withCredentials: true
      })
      .withAutomaticReconnect()
      .build();


    this.hubConnection.on('ProjectUpdated', (event: ProjectUpdatedEvent) => {
      this.projectUpdated$.next(event);
    });

    this.hubConnection.on('MemberAdded', (event: ProjectMemberAddedEvent) => {
      this.memberAdded$.next(event);
    });

    this.hubConnection.on('MemberRemoved', (event: ProjectMemberRemovedEvent) => {
      this.memberRemoved$.next(event);
    });

    this.hubConnection.on('MemberRoleChanged', (event: ProjectMemberRoleChangedEvent) => {
      this.memberRoleChanged$.next(event);
    });

    this.hubConnection.on('InviteStatusChanged', (event: InviteStatusChangedEvent) => {
      this.inviteStatusChanged$.next(event);
    });

    try {
      await this.hubConnection.start();
      console.log('Project SignalR connection established');
    } catch (error) {
      console.error('Error establishing SignalR connection:', error);
      throw error;
    }
  }

  async disconnect(): Promise<void> {
    if (this.hubConnection && this.hubConnection.state !== HubConnectionState.Disconnected) {
      await this.hubConnection.stop();
      console.log('Project SignalR connection stopped');
    }
  }

  async joinProject(projectId: string): Promise<void> {
    if (!this.hubConnection || this.hubConnection.state !== HubConnectionState.Connected) {
      await this.connect();
    }

    if (this.hubConnection) {
      try {
        await this.hubConnection.invoke('JoinProject', projectId);
      } catch (error) {
        console.error('Error joining project:', error);
        throw error;
      }
    }
  }

  async leaveProject(projectId: string): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      try {
        await this.hubConnection.invoke('LeaveProject', projectId);
      } catch (error) {
        console.error('Error leaving project:', error);
      }
    }
  }

  isConnected(): boolean {
    return !!this.hubConnection && this.hubConnection.state === HubConnectionState.Connected;
  }

  ngOnDestroy(): void {
    this.disconnect();
  }
}
