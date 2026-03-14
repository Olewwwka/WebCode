import { Injectable, signal, OnDestroy } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { Subject } from 'rxjs';

export interface LogOutputEvent {
  jobId: string;
  line: string;
  timestamp: string;
}

export interface ExecutionCompletedEvent {
  jobId: string;
  status: string;
  output?: string;
  error?: string;
  executionTime?: number;
}

@Injectable({
  providedIn: 'root'
})
export class ExecutionSignalRService implements OnDestroy {
  private hubConnection?: HubConnection;
  private readonly API_URL = 'http://localhost:5000'; 
  private readonly ACCESS_TOKEN_KEY = 'access_token';

  
  logOutput$ = new Subject<LogOutputEvent>();
  executionCompleted$ = new Subject<ExecutionCompletedEvent>();

  private connectedJobs = signal<Set<string>>(new Set());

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
      .withUrl(`${this.API_URL}/hubs/execution`, {
        accessTokenFactory: () => token,
        withCredentials: true
      })
      .withAutomaticReconnect()
      .build();

    
    this.hubConnection.on('LogOutput', (event: LogOutputEvent) => {
      this.logOutput$.next(event);
    });

    this.hubConnection.on('ExecutionCompleted', (event: ExecutionCompletedEvent) => {
      this.executionCompleted$.next(event);
      
      this.connectedJobs.update(jobs => {
        const newSet = new Set(jobs);
        newSet.delete(event.jobId);
        return newSet;
      });
    });

    try {
      await this.hubConnection.start();
      console.log('Execution SignalR connection established');
    } catch (error) {
      console.error('Error establishing SignalR connection:', error);
    }
  }

  async disconnect(): Promise<void> {
    if (this.hubConnection && this.hubConnection.state !== HubConnectionState.Disconnected) {
      await this.hubConnection.stop();
      console.log('Execution SignalR connection stopped');
    }
  }

  async joinExecutionGroup(jobId: string): Promise<void> {
    if (!this.hubConnection || this.hubConnection.state !== HubConnectionState.Connected) {
      await this.connect();
    }

    if (this.hubConnection) {
      try {
        await this.hubConnection.invoke('JoinExecutionGroup', jobId);
        this.connectedJobs.update(jobs => {
          const newSet = new Set(jobs);
          newSet.add(jobId);
          return newSet;
        });
      } catch (error) {
        console.error('Error joining execution group:', error);
      }
    }
  }

  async leaveExecutionGroup(jobId: string): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      try {
        await this.hubConnection.invoke('LeaveExecutionGroup', jobId);
        this.connectedJobs.update(jobs => {
          const newSet = new Set(jobs);
          newSet.delete(jobId);
          return newSet;
        });
      } catch (error) {
        console.error('Error leaving execution group:', error);
      }
    }
  }

  isConnected(): boolean {
    return this.hubConnection?.state === HubConnectionState.Connected;
  }

  ngOnDestroy(): void {
    this.disconnect();
  }
}

