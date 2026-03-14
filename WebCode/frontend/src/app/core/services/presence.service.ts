import { Injectable, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';

@Injectable({
  providedIn: 'root'
})
export class PresenceService {
  private hubConnection?: HubConnection;
  private readonly API_URL = 'http://localhost:5067';
  private readonly ACCESS_TOKEN_KEY = 'access_token';

  onlineUsers = signal<Set<string>>(new Set());

  async createHubConnection(): Promise<void> {
    const token = localStorage.getItem(this.ACCESS_TOKEN_KEY);
    
    if (!token) {
      return;
    }

    this.hubConnection = new HubConnectionBuilder()
      .withUrl(`${this.API_URL}/hubs/presence`, {
        accessTokenFactory: () => token,
        withCredentials: true
      })
      .withAutomaticReconnect()
      .build();

    await this.hubConnection.start();
    console.log('SignalR connection established');

    this.hubConnection.on('UserOnline', (userId: string) => {
      this.onlineUsers.update(users => {
        const newSet = new Set(users);
        newSet.add(userId);
        return newSet;
      });
      console.log('User online:', userId);
    });

    this.hubConnection.on('UserOffline', (userId: string) => {
      this.onlineUsers.update(users => {
        const newSet = new Set(users);
        newSet.delete(userId);
        return newSet;
      });
      console.log('User offline:', userId);
    });

    this.hubConnection.onreconnecting(() => {
      console.log('SignalR reconnecting...');
    });

    this.hubConnection.onreconnected(() => {
      console.log('SignalR reconnected');
    });
  }

  async stopHubConnection(): Promise<void> {
    if (this.hubConnection && this.hubConnection.state !== HubConnectionState.Disconnected) {
      await this.hubConnection.stop();
      console.log('SignalR connection stopped');
    }
  }

  isUserOnline(userId: string): boolean {
    return this.onlineUsers().has(userId);
  }
}