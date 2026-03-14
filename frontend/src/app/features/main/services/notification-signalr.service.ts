import { Injectable, signal, inject, effect } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { NotificationDto } from '../models/notification.dto';
import { AuthService } from '../../auth/services/auth.service';

@Injectable({
  providedIn: 'root'
})
export class NotificationSignalRService {
  private authService = inject(AuthService);
  private hubConnection?: signalR.HubConnection;

  public notifications = signal<NotificationDto[]>([]);
  public unreadCount = signal<number>(0);
  public isConnected = signal<boolean>(false);

  constructor() {

    const token = this.authService.getAccessToken();
    if (token) {
      this.startConnection();
    }


    effect(() => {
      const isAuthenticated = this.authService.isAuthenticated();
      const token = this.authService.getAccessToken();

      if (isAuthenticated && token && !this.isConnected()) {

        this.startConnection();
      } else if (!isAuthenticated && this.isConnected()) {

        this.stopConnection();
      }
    });
  }

  private async startConnection(): Promise<void> {
    const token = this.authService.getAccessToken();
    if (!token) {
      console.warn('No token available for SignalR connection');
      return;
    }

    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl('http://localhost:5000/hubs/notifications', {
        accessTokenFactory: () => token,
        skipNegotiation: true,
        transport: signalR.HttpTransportType.WebSockets
      })
      .withAutomaticReconnect()
      .build();

    this.hubConnection.on('NotificationReceived', (notification: NotificationDto) => {
      this.notifications.update(notifications => [notification, ...notifications]);
      this.unreadCount.update(count => count + 1);
    });

    this.hubConnection.onreconnecting(() => {
      this.isConnected.set(false);
    });

    this.hubConnection.onreconnected(() => {
      this.isConnected.set(true);
    });

    try {
      await this.hubConnection.start();
      this.isConnected.set(true);
      console.log('Notification SignalR connection started');
    } catch (err) {
      console.error('Error starting Notification SignalR connection:', err);
      this.isConnected.set(false);
    }
  }

  public async stopConnection(): Promise<void> {
    if (this.hubConnection) {
      await this.hubConnection.stop();
      this.isConnected.set(false);
    }
  }
}
